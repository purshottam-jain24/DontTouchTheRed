using System;

namespace DTTR.Game
{
    public enum GameState { Ready, Playing, Paused, GameOver }

    public enum TapResult { Ignored, Miss, Safe, Red, Shielded }

    /// <summary>
    /// The whole game rule set, independent of Unity. Call <see cref="Update"/> every frame
    /// with the real elapsed time, and <see cref="Tap"/> when the player touches the play area.
    /// Nothing here allocates after construction.
    /// </summary>
    public sealed class GameEngine
    {
        public const int PoolSize = 16;

        readonly DifficultyConfig _cfg;
        readonly Circle[] _circles = new Circle[PoolSize];
        readonly XorShiftRandom _rng = new XorShiftRandom(1);
        IGameListener _listener;

        float _width, _height;
        float _spawnTimerMs;
        float _graceMs;
        float _sinceTapMs;
        float _lastTapX, _lastTapY;
        bool _hasTap;
        int _activeCount, _safeCount, _redCount;
        DifficultyParams _params;

        public GameState State { get; private set; } = GameState.Ready;
        public int Score { get; private set; }
        public int Level { get; private set; } = 1;
        public int BlueTaps { get; private set; }
        public int RevivesUsed { get; private set; }
        public bool HasRevived => RevivesUsed > 0;
        public int RevivesLeft => Math.Max(0, _cfg.MaxRevivesPerRun - RevivesUsed);
        /// <summary>Absorbs the next red touch (a rewarded "shield start").</summary>
        public bool ShieldActive { get; private set; }
        public float ElapsedMs { get; private set; }
        public DifficultyConfig Config => _cfg;
        public DifficultyParams Current => _params;
        public int ActiveCount => _activeCount;
        public bool InGrace => _graceMs > 0f;
        public float Width => _width;
        public float Height => _height;

        public Phase Phase => Difficulty.PhaseForLevel(Level, _cfg);
        public float LevelProgress => Difficulty.ProgressInLevel(Score, _cfg);
        public bool CanRevive => State == GameState.GameOver && RevivesLeft > 0;

        public GameEngine(DifficultyConfig config = null)
        {
            _cfg = config ?? DifficultyConfig.Default;
            for (int i = 0; i < PoolSize; i++) _circles[i] = new Circle(i);
            _params = Difficulty.Evaluate(0, _cfg);
        }

        public void SetListener(IGameListener listener) => _listener = listener;

        /// <summary>Play-area size in dp. Circles are kept inside it.</summary>
        public void SetBounds(float widthDp, float heightDp)
        {
            _width = widthDp;
            _height = heightDp;
        }

        public Circle GetCircle(int slot) => _circles[slot];

        /// <summary>Starts a fresh run. Removes any circles silently (the view resets itself).</summary>
        public void StartRun(uint seed, bool shield = false)
        {
            ShieldActive = shield;
            for (int i = 0; i < PoolSize; i++) _circles[i].Active = false;
            _activeCount = _safeCount = _redCount = 0;
            _rng.Reset(seed);
            Score = 0;
            Level = 1;
            BlueTaps = 0;
            RevivesUsed = 0;
            ElapsedMs = 0f;
            _graceMs = 0f;
            _hasTap = false;
            _sinceTapMs = float.MaxValue;
            _params = Difficulty.Evaluate(0, _cfg);
            _spawnTimerMs = Math.Max(0f, _params.SpawnIntervalMs - _cfg.FirstSpawnDelayMs);
            State = GameState.Playing;
        }

        public void Pause()
        {
            if (State == GameState.Playing) State = GameState.Paused;
        }

        public void Resume()
        {
            if (State == GameState.Paused) State = GameState.Playing;
        }

        /// <summary>Continue after game over: clears every red and gives a grace period with no spawns.</summary>
        public bool Revive()
        {
            if (!CanRevive) return false;
            RevivesUsed++;
            for (int i = 0; i < PoolSize; i++)
            {
                Circle c = _circles[i];
                if (c.Active && c.Kind == CircleKind.Red)
                {
                    _listener?.OnCircleCleared(c);
                    Release(c);
                }
            }
            _graceMs = _cfg.ReviveGraceMs;
            _spawnTimerMs = 0f;
            State = GameState.Playing;
            return true;
        }

        public void Update(float deltaSeconds)
        {
            if (State != GameState.Playing) return;

            float dt = deltaSeconds * 1000f;
            if (dt <= 0f) return;
            if (dt > _cfg.MaxFrameDeltaMs) dt = _cfg.MaxFrameDeltaMs;

            ElapsedMs += dt;
            if (_hasTap && _sinceTapMs < float.MaxValue) _sinceTapMs += dt;

            // Age circles; remove the ones whose time is up.
            for (int i = 0; i < PoolSize; i++)
            {
                Circle c = _circles[i];
                if (!c.Active) continue;
                c.AgeMs += dt;
                if (c.AgeMs >= c.LifetimeMs)
                {
                    _listener?.OnCircleExpired(c);
                    Release(c);
                }
            }

            EnforceRedNeedsSafe();

            if (_graceMs > 0f)
            {
                _graceMs -= dt;
                return;
            }

            _spawnTimerMs += dt;
            if (_spawnTimerMs >= _params.SpawnIntervalMs)
            {
                if (_activeCount < _params.MaxCircles)
                {
                    // Whether or not a fair spot was found, this spawn slot is used up.
                    TrySpawn(PickKind());
                    _spawnTimerMs -= _params.SpawnIntervalMs;
                    if (_spawnTimerMs > _params.SpawnIntervalMs) _spawnTimerMs = 0f;
                }
                else
                {
                    // Screen is full: spawn as soon as a slot frees up.
                    _spawnTimerMs = _params.SpawnIntervalMs;
                }
            }
        }

        /// <summary>Player touched the play area at (x, y) in dp.</summary>
        public TapResult Tap(float x, float y)
        {
            if (State != GameState.Playing) return TapResult.Ignored;

            _lastTapX = x;
            _lastTapY = y;
            _sinceTapMs = 0f;
            _hasTap = true;

            Circle hit = null;
            float bestD2 = float.MaxValue;
            for (int i = 0; i < PoolSize; i++)
            {
                Circle c = _circles[i];
                if (!c.Active) continue;
                float reach = c.Radius + (c.IsSafe ? _cfg.SafeTapMarginDp : 0f);
                float dx = x - c.X, dy = y - c.Y;
                float d2 = dx * dx + dy * dy;
                if (d2 <= reach * reach && d2 < bestD2)
                {
                    bestD2 = d2;
                    hit = c;
                }
            }

            if (hit == null) return TapResult.Miss;

            if (hit.Kind == CircleKind.Red)
            {
                if (ShieldActive)
                {
                    ShieldActive = false;
                    _listener?.OnShieldUsed(hit);
                    Release(hit);
                    EnforceRedNeedsSafe();
                    return TapResult.Shielded;
                }
                State = GameState.GameOver;
                _listener?.OnGameOver(hit);
                return TapResult.Red;
            }

            int points = hit.Kind == CircleKind.Blue ? _cfg.BluePoints : _cfg.GreenPoints;
            if (hit.Kind == CircleKind.Blue) BlueTaps++;
            _listener?.OnCircleTapped(hit, points);
            Release(hit);
            AddScore(points);
            EnforceRedNeedsSafe();
            return TapResult.Safe;
        }

        void AddScore(int points)
        {
            Score += points;
            _params = Difficulty.Evaluate(Score, _cfg);
            _listener?.OnScoreChanged(Score);

            int level = Difficulty.LevelForScore(Score, _cfg);
            if (level != Level)
            {
                Level = level;
                _listener?.OnLevelChanged(level);
            }
        }

        CircleKind PickKind()
        {
            float roll = _rng.NextFloat();
            if (roll < _params.RedChance) return CircleKind.Red;
            if (roll < _params.RedChance + _params.BlueChance) return CircleKind.Blue;
            return CircleKind.Green;
        }

        /// <summary>Spawns a circle if a fair position exists. Returns false if the spawn was skipped.</summary>
        bool TrySpawn(CircleKind kind)
        {
            // A red may only appear while a safe circle is on screen.
            if (kind == CircleKind.Red && _safeCount == 0) kind = CircleKind.Green;

            float radius = _params.DiameterDp * 0.5f;
            if (!FindPosition(kind, radius, out float x, out float y)) return false;

            Circle c = Acquire();
            if (c == null) return false;

            c.Kind = kind;
            c.X = x;
            c.Y = y;
            c.Radius = radius;
            c.AgeMs = 0f;
            c.LifetimeMs = kind == CircleKind.Green ? _params.GreenLifetimeMs
                         : kind == CircleKind.Blue ? _params.BlueLifetimeMs
                         : _params.RedLifetimeMs;

            if (c.IsSafe) _safeCount++; else _redCount++;
            _listener?.OnCircleSpawned(c);
            return true;
        }

        bool FindPosition(CircleKind kind, float radius, out float x, out float y)
        {
            x = y = 0f;
            float inset = radius + _cfg.EdgeMarginDp;
            float minX = inset, maxX = _width - inset;
            float minY = inset, maxY = _height - inset;
            if (maxX < minX || maxY < minY) return false;

            bool avoidTap = kind == CircleKind.Red && _hasTap && _sinceTapMs < _cfg.RedTapExclusionMs;
            float tapClear = radius + _cfg.RedTapExclusionDp;

            for (int attempt = 0; attempt < _cfg.MaxPlacementAttempts; attempt++)
            {
                float px = _rng.Range(minX, maxX);
                float py = _rng.Range(minY, maxY);

                if (avoidTap)
                {
                    float tx = px - _lastTapX, ty = py - _lastTapY;
                    if (tx * tx + ty * ty < tapClear * tapClear) continue;
                }

                if (Overlaps(px, py, radius)) continue;

                x = px;
                y = py;
                return true;
            }
            return false;
        }

        bool Overlaps(float x, float y, float radius)
        {
            for (int i = 0; i < PoolSize; i++)
            {
                Circle o = _circles[i];
                if (!o.Active) continue;
                float min = radius + o.Radius + _cfg.MinGapDp;
                float dx = x - o.X, dy = y - o.Y;
                if (dx * dx + dy * dy < min * min) return true;
            }
            return false;
        }

        /// <summary>
        /// If reds are on screen with no safe circle, add a green straight away.
        /// If there is no fair spot for it, clear the reds instead.
        /// </summary>
        void EnforceRedNeedsSafe()
        {
            if (_redCount == 0 || _safeCount > 0) return;
            if (TrySpawn(CircleKind.Green)) return;

            for (int i = 0; i < PoolSize; i++)
            {
                Circle c = _circles[i];
                if (c.Active && c.Kind == CircleKind.Red)
                {
                    _listener?.OnCircleCleared(c);
                    Release(c);
                }
            }
        }

        Circle Acquire()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                Circle c = _circles[i];
                if (c.Active) continue;
                c.Active = true;
                _activeCount++;
                return c;
            }
            return null;
        }

        void Release(Circle c)
        {
            if (!c.Active) return;
            c.Active = false;
            _activeCount--;
            if (c.IsSafe) _safeCount--; else _redCount--;
        }
    }
}
