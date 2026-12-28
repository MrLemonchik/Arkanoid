using System.Reflection;
using System.Text.Json;
using Xunit;
using Arkanoid;

namespace Arkanoid.Tests
{
    public class ArkanoidTests
    {
        [Fact]
        public void Ball_Move_ChangesCoordinates()
        {
            Ball ball = new Ball(10, 10, 2, -1);
            ball.Move();

            Assert.Equal(12, ball.X);
            Assert.Equal(9, ball.Y);
        }

        [Fact]
        public void Bonus_Move_IncreasesYByFallSpeed()
        {
            Bonus bonus = new Bonus(10, 5, BonusType.ExpandPaddle);
            bonus.Move();

            Assert.Equal(5.5, bonus.Y);
        }

        [Fact]
        public void Paddle_MoveLeft_ChangesPosition()
        {
            Paddle paddle = new Paddle(20, 22);
            paddle.MoveLeft();

            Assert.Equal(18, paddle.X);
        }

        [Fact]
        public void Paddle_MoveLeft_DoesNotCrossBorder()
        {
            Paddle paddle = new Paddle(1, 22);
            paddle.MoveLeft();

            Assert.Equal(1, paddle.X);
        }

        [Fact]
        public void Paddle_MoveRight_ChangesPosition()
        {
            Paddle paddle = new Paddle(20, 22);
            paddle.MoveRight(80);

            Assert.Equal(22, paddle.X);
        }

        [Fact]
        public void Paddle_MoveRight_DoesNotCrossBorder()
        {
            Paddle paddle = new Paddle(69, 22);
            paddle.MoveRight(80);

            Assert.Equal(69, paddle.X);
        }

        [Fact]
        public void Brick_IsDestroyed_WhenHealthIsZero()
        {
            Brick brick = new Brick(10, 5);
            brick.Health--;

            Assert.True(brick.IsDestroyed);
        }

        [Fact]
        public void Brick_IsNotDestroyed_WhenHealthIsPositive()
        {
            Brick brick = new Brick(10, 5) { Health = 2 };

            Assert.False(brick.IsDestroyed);
        }

        [Fact]
        public void CollisionHandler_HandleWallCollision_BouncesOffLeftWall()
        {
            Ball ball = new Ball(1, 10, -2, 1);
            GameState state = new GameState();

            new CollisionHandler().HandleWallCollision(ball, state);

            Assert.Equal(2, ball.VelocityX);
        }

        [Fact]
        public void CollisionHandler_HandleWallCollision_BouncesOffRightWall()
        {
            GameState state = new GameState();
            Ball ball = new Ball(state.FieldWidth - 2, 10, 2, 1);

            new CollisionHandler().HandleWallCollision(ball, state);

            Assert.Equal(-2, ball.VelocityX);
        }

        [Fact]
        public void CollisionHandler_HandleWallCollision_BouncesOffTopWall()
        {
            Ball ball = new Ball(10, 1, 1, -2);
            GameState state = new GameState();

            new CollisionHandler().HandleWallCollision(ball, state);

            Assert.Equal(2, ball.VelocityY);
        }

        [Fact]
        public void CollisionHandler_HandlePaddleCollision_BouncesBall()
        {
            Paddle paddle = new Paddle(20, 22);
            Ball ball = new Ball(25, 21.5, 1, 1);

            new CollisionHandler().HandlePaddleCollision(ball, paddle);

            Assert.Equal(-1, ball.VelocityY);
            Assert.Equal(0, ball.VelocityX, 5);
        }

        [Fact]
        public void CollisionHandler_HandlePaddleCollision_DoesNothingWhenBallMovesUp()
        {
            Paddle paddle = new Paddle(20, 22);
            Ball ball = new Ball(25, 21.5, 1, -1);

            new CollisionHandler().HandlePaddleCollision(ball, paddle);

            Assert.Equal(-1, ball.VelocityY);
            Assert.Equal(1, ball.VelocityX);
        }

        [Fact]
        public void CollisionHandler_HandleBrickCollision_DestroysBrickAndAddsScore()
        {
            GameState state = new GameState();
            Brick brick = new Brick(10, 5);
            state.Bricks.Add(brick);

            Ball ball = new Ball(12, 5, 1, 1);

            new CollisionHandler().HandleBrickCollision(ball, state);

            Assert.True(brick.IsDestroyed);
            Assert.Equal(10, state.Score);
            Assert.Equal(-1, ball.VelocityY);
        }

        [Fact]
        public void CollisionHandler_HandleBrickCollision_IgnoresDestroyedBrick()
        {
            GameState state = new GameState();
            Brick brick = new Brick(10, 5) { Health = 0 };
            state.Bricks.Add(brick);

            Ball ball = new Ball(12, 5, 1, 1);

            new CollisionHandler().HandleBrickCollision(ball, state);

            Assert.Equal(0, state.Score);
            Assert.Equal(1, ball.VelocityY);
        }

        [Fact]
        public void Level_Generate_CreatesFiftyBricks()
        {
            GameState state = new GameState();
            state.Bricks.Add(new Brick(1, 1));

            new Level().Generate(state);

            Assert.Equal(50, state.Bricks.Count);
            Assert.Equal(8, state.Bricks[0].X);
            Assert.Equal(3, state.Bricks[0].Y);
            Assert.Equal(71, state.Bricks[^1].X);
            Assert.Equal(11, state.Bricks[^1].Y);
        }

        [Fact]
        public void GameState_Constructor_SetsDefaultValues()
        {
            GameState state = new GameState();

            Assert.Equal(GameStatus.NotStarted, state.Status);
            Assert.Equal(80, state.FieldWidth);
            Assert.Equal(25, state.FieldHeight);
            Assert.Equal(35, state.Paddle.X);
            Assert.Equal(22, state.Paddle.Y);
        }

        [Fact]
        public void GameState_Serialization_RestoresObjects()
        {
            GameState state = new GameState();

            state.Score = 150;
            state.Balls.Add(new Ball(20, 10, 1, -1));
            state.Bricks.Add(new Brick(5, 3));
            state.Bonuses.Add(new Bonus(15, 8, BonusType.ExtraBalls));

            string json = JsonSerializer.Serialize(state);
            GameState? restored =
                JsonSerializer.Deserialize<GameState>(json);

            Assert.NotNull(restored);
            Assert.Equal(150, restored.Score);
            Assert.Single(restored.Balls);
            Assert.Single(restored.Bricks);
            Assert.Single(restored.Bonuses);
            Assert.Equal(20, restored.Balls[0].X);
            Assert.Equal(
                BonusType.ExtraBalls,
                restored.Bonuses[0].Type);
        }

        [Fact]
        public void SaveManager_SaveAndLoad_RestoresState()
        {
            RunWithTemporarySaveFile(() =>
            {
                SaveManager manager = new SaveManager();

                GameState state = new GameState
                {
                    Score = 123
                };

                state.Balls.Add(
                    new Ball(4, 5, 1, -1));

                manager.Save(state);

                GameState? loaded = manager.Load();

                Assert.NotNull(loaded);
                Assert.Equal(123, loaded.Score);
                Assert.Single(loaded.Balls);
                Assert.Equal(4, loaded.Balls[0].X);
            });
        }

        [Fact]
        public void SaveManager_HasSave_ReturnsCorrectValue()
        {
            RunWithTemporarySaveFile(() =>
            {
                SaveManager manager = new SaveManager();

                Assert.False(manager.HasSave());

                manager.Save(new GameState());

                Assert.True(manager.HasSave());
            });
        }

        [Fact]
        public void SaveManager_Load_ReturnsNullWhenFileDoesNotExist()
        {
            RunWithTemporarySaveFile(() =>
            {
                Assert.Null(
                    new SaveManager().Load());
            });
        }

        [Fact]
        public void SaveManager_Load_ReturnsNullForInvalidJson()
        {
            RunWithTemporarySaveFile(() =>
            {
                File.WriteAllText(
                    "savegame.json",
                    "not json");

                Assert.Null(
                    new SaveManager().Load());
            });
        }

        [Fact]
        public void Game_Constructor_InitializesNewGame()
        {
            Game game = new Game();

            GameState state = GetGameState(game);

            Assert.Equal(
                GameStatus.Running,
                state.Status);

            Assert.Single(state.Balls);
            Assert.Equal(50, state.Bricks.Count);
        }

        [Fact]
        public void Game_Constructor_UsesLoadedState()
        {
            GameState loaded = new GameState
            {
                Status = GameStatus.NotStarted,
                Score = 77
            };

            loaded.Balls.Add(
                new Ball(3, 4, 1, 1));

            Game game = new Game(loaded);

            GameState state = GetGameState(game);

            Assert.Same(loaded, state);

            Assert.Equal(
                GameStatus.Running,
                state.Status);

            Assert.Equal(77, state.Score);
            Assert.Single(state.Balls);
        }

        [Fact]
        public void Game_Update_RemovesLostBallAndSetsLostStatus()
        {
            GameState state = new GameState
            {
                Status = GameStatus.Running
            };

            state.Bricks.Add(
                new Brick(10, 5));

            state.Balls.Add(
                new Ball(
                    10,
                    state.FieldHeight - 2,
                    0,
                    2));

            Game game = new Game(state);

            InvokePrivate(game, "Update");

            Assert.Empty(state.Balls);

            Assert.Equal(
                GameStatus.Lost,
                state.Status);
        }

        [Fact]
        public void Game_Update_RemovesDestroyedBricksAndSetsWonStatus()
        {
            GameState state = new GameState
            {
                Status = GameStatus.Running
            };

            state.Balls.Add(
                new Ball(40, 15, 0, 0));

            state.Bricks.Add(
                new Brick(10, 5)
                {
                    Health = 0
                });

            Game game = new Game(state);

            InvokePrivate(game, "Update");

            Assert.Empty(state.Bricks);

            Assert.Equal(
                GameStatus.Won,
                state.Status);
        }

        [Fact]
        public void Game_Update_AppliesExpandPaddleBonus()
        {
            GameState state =
                CreateStateForBonus(
                    BonusType.ExpandPaddle);

            Game game = new Game(state);

            InvokePrivate(game, "Update");

            Assert.Equal(
                16,
                state.Paddle.Width);

            Assert.Empty(state.Bonuses);
        }

        [Fact]
        public void Game_ApplyBonus_ExpandPaddle_DoesNotExceedMaximumWidth()
        {
            GameState state = new GameState();

            state.Paddle.Width = 22;

            Game game = new Game(state);

            InvokePrivate(
                game,
                "ApplyBonus",
                new Bonus(
                    0,
                    0,
                    BonusType.ExpandPaddle));

            Assert.Equal(
                24,
                state.Paddle.Width);
        }

        [Fact]
        public void Game_ApplyBonus_ExpandBall_ChangesAllBallSizes()
        {
            GameState state = new GameState();

            state.Balls.Add(
                new Ball(10, 10, 1, 1));

            state.Balls.Add(
                new Ball(20, 10, -1, 1));

            Game game = new Game(state);

            InvokePrivate(
                game,
                "ApplyBonus",
                new Bonus(
                    0,
                    0,
                    BonusType.ExpandBall));

            Assert.All(
                state.Balls,
                ball => Assert.Equal(
                    2,
                    ball.Size));
        }

        [Fact]
        public void Game_ApplyBonus_ExtraBalls_AddsTwoBalls()
        {
            GameState state = new GameState();

            state.Balls.Add(
                new Ball(10, 10, 1, 1));

            Game game = new Game(state);

            int before =
                state.Balls.Count;

            InvokePrivate(
                game,
                "ApplyBonus",
                new Bonus(
                    0,
                    0,
                    BonusType.ExtraBalls));

            Assert.Equal(
                before + 2,
                state.Balls.Count);
        }

        private static GameState CreateStateForBonus(
            BonusType type)
        {
            GameState state = new GameState
            {
                Status = GameStatus.Running
            };

            state.Balls.Add(
                new Ball(40, 15, 0, 0));

            state.Bricks.Add(
                new Brick(10, 5));

            state.Bonuses.Add(
                new Bonus(
                    state.Paddle.X + 1,
                    state.Paddle.Y - 1.5,
                    type));

            return state;
        }

        private static GameState GetGameState(
            Game game)
        {
            FieldInfo field =
                typeof(Game).GetField(
                    "state",
                    BindingFlags.NonPublic |
                    BindingFlags.Instance)!;

            return (GameState)
                field.GetValue(game)!;
        }

        private static void InvokePrivate(
            Game game,
            string methodName,
            params object[] parameters)
        {
            MethodInfo method =
                typeof(Game).GetMethod(
                    methodName,
                    BindingFlags.NonPublic |
                    BindingFlags.Instance)!;

            method.Invoke(
                game,
                parameters);
        }

        private static void RunWithTemporarySaveFile(
            Action action)
        {
            string originalDirectory =
                Directory.GetCurrentDirectory();

            string tempDirectory =
                Path.Combine(
                    Path.GetTempPath(),
                    "ArkanoidTests_" +
                    Guid.NewGuid());

            Directory.CreateDirectory(
                tempDirectory);

            try
            {
                Directory.SetCurrentDirectory(
                    tempDirectory);

                action();
            }
            finally
            {
                Directory.SetCurrentDirectory(
                    originalDirectory);

                Directory.Delete(
                    tempDirectory,
                    true);
            }
        }
    }
}