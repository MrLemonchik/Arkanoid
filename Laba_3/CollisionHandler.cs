
namespace Arkanoid
{
    public class CollisionHandler
    {
        private readonly Random random = new Random();

        public void HandleWallCollision(Ball ball, GameState state)
        {
            var radius = GetBallRadius(ball);
            double left = 1 + radius.X;
            double right = state.FieldWidth - 2 - radius.X;
            double top = 1 + radius.Y;

            if (ball.X <= left)
            {
                ball.X = left;
                ball.VelocityX = Math.Abs(ball.VelocityX);
            }
            else if (ball.X >= right)
            {
                ball.X = right;
                ball.VelocityX = -Math.Abs(ball.VelocityX);
            }

            if (ball.Y <= top)
            {
                ball.Y = top;
                ball.VelocityY = Math.Abs(ball.VelocityY);
            }
        }

        public void HandlePaddleCollision(Ball ball, Paddle paddle)
        {
            var radius = GetBallRadius(ball);
            double top = paddle.Y - 1;
            if (ball.VelocityY > 0 &&
                TouchesRectangle(ball, radius, paddle.X, top, paddle.X + paddle.Width, paddle.Y))
            {
                if (radius.Y > 0)
                    ball.Y = top - radius.Y;

                ball.VelocityY *= -1;

                double hitPosition =
                    Math.Clamp((ball.X - paddle.X) / paddle.Width, 0, 1);

                ball.VelocityX = (hitPosition - 0.5) * 4;
            }
        }

        public void HandleBrickCollision(Ball ball, GameState state)
        {
            var radius = GetBallRadius(ball);
            foreach (var brick in state.Bricks)
            {
                if (brick.IsDestroyed)
                    continue;

                double top = brick.Y;
                double bottom = top + 1;
                if (!TouchesRectangle(ball, radius, brick.X, top, brick.X + brick.Width, bottom))
                    continue;

                // После отскока мяч может ещё касаться грани, двигаясь от неё.
                if (radius.Y > 0 &&
                    ((ball.Y <= top - radius.Y && ball.VelocityY < 0) ||
                     (ball.Y >= bottom + radius.Y && ball.VelocityY > 0)))
                    continue;

                brick.Health--;
                ball.VelocityY *= -1;
                if (radius.Y > 0 && ball.VelocityY != 0)
                    ball.Y = ball.VelocityY < 0 ? top - radius.Y : bottom + radius.Y;

                if (brick.IsDestroyed)
                {
                    state.Score += brick.Points;

                    // Шанс выпадения бонуса - 25%
                    if (random.Next(100) < 25)
                    {
                        BonusType type = (BonusType)random.Next(0, 3);
                        state.Bonuses.Add(new Bonus(brick.X + brick.Width / 2.0, brick.Y, type));
                    }
                }

                break;
            }
        }

        private static (double X, double Y) GetBallRadius(Ball ball)
        {
            // Игровые единицы по горизонтали и вертикали имеют разный масштаб.
            return ball.Size > 1 ? (ball.Size / 2.0, ball.Size / 4.0) : (0, 0);
        }

        private static bool TouchesRectangle(Ball ball, (double X, double Y) radius,
            double left, double top, double right, double bottom)
        {
            double closestX = Math.Clamp(ball.X, left, right);
            double closestY = Math.Clamp(ball.Y, top, bottom);
            if (radius.X == 0)
                return ball.X == closestX && ball.Y == closestY;

            double gapX = (ball.X - closestX) / radius.X;
            double gapY = (ball.Y - closestY) / radius.Y;
            return gapX * gapX + gapY * gapY <= 1;
        }
    }
}
