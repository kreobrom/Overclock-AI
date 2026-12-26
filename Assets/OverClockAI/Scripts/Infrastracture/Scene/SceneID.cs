using System;

namespace ArchitectApp.Infrastracture
{
    public enum SceneId
    {
        Boot,
        Loader,
        Menu,
        Intro,
        Game
    }

    public static class SceneIdExtensions
    {
        public static string ToSceneName(this SceneId sceneId)
        {
            switch (sceneId)
            {
                case SceneId.Boot: return "Boot";
                case SceneId.Loader: return "loader";
                case SceneId.Menu: return "Menu";
                case SceneId.Intro: return "Intro";
                case SceneId.Game: return "Game";
                default:
                    throw new ArgumentOutOfRangeException(nameof(sceneId), sceneId, null);
            }
        }
    }
}
