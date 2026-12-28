
using System.Text.Json;

namespace Arkanoid
{
    public class SaveManager
    {
        private const string SavePath = "savegame.json";
        private readonly string savePath;
        private readonly string? legacySavePath;

        private string LoadPath => legacySavePath != null && !File.Exists(savePath)
            ? legacySavePath
            : savePath;

        private readonly JsonSerializerOptions options =
            new JsonSerializerOptions
            {
                WriteIndented = true
            };

        public SaveManager() : this(SavePath)
        {
        }

        public SaveManager(string savePath, string? legacySavePath = null)
        {
            this.savePath = savePath;
            this.legacySavePath = legacySavePath;
        }

        public bool HasSave()
        {
            return File.Exists(LoadPath);
        }

        public void Save(GameState state)
        {
            if (TrySave(state, out string? error))
                Console.WriteLine("Игра успешно сохранена!");
            else
                Console.WriteLine("Ошибка сохранения: " + error);
        }

        public bool TrySave(GameState state, out string? error)
        {
            string temporaryPath = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string? directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonSerializer.Serialize(state, options);
                File.WriteAllText(temporaryPath, json);
                File.Move(temporaryPath, savePath, overwrite: true);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    try
                    {
                        File.Delete(temporaryPath);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        public GameState? Load()
        {
            try
            {
                string path = LoadPath;
                if (!File.Exists(path))
                {
                    Console.WriteLine("Сохранение не найдено.");
                    return null;
                }

                string json = File.ReadAllText(path);

                GameState? state =
                    JsonSerializer.Deserialize<GameState>(json, options);

                if (state == null ||
                    state.Paddle == null ||
                    state.Balls == null ||
                    state.Bricks == null ||
                    state.Bonuses == null)
                {
                    Console.WriteLine("Файл сохранения повреждён.");
                    return null;
                }

                Console.WriteLine("Игра успешно загружена!");

                return state;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка загрузки: " + ex.Message);
                return null;
            }
        }
    }
}
