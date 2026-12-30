// Firmas mínimas de SMAPI, solo para compilar sin tenerlo instalado. No se distribuye.
using System;
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace StardewModdingAPI
{
    public enum LogLevel { Trace, Debug, Info, Warn, Error, Alert }
    public interface IMonitor { void Log(string message, LogLevel level = LogLevel.Trace); }
    public interface IModHelper { string DirectoryPath { get; } Events.IModEvents Events { get; } IInputHelper Input { get; } T ReadConfig<T>() where T : class, new(); }
    public enum SButton { MouseLeft = 1000, ControllerA = 6096 }
    public interface IInputHelper { void Suppress(SButton button); }
    public interface IMod { }
    public abstract class Mod : IMod { public static IMonitor M; public IModHelper Helper { get { return null; } } public IMonitor Monitor { get { return M; } } public abstract void Entry(IModHelper helper); }
    public static class Constants
    {
        public static string GamePath { get { return System.IO.Path.GetDirectoryName(typeof(StardewValley.Game1).Assembly.Location); } }
        public static string SavesPath { get { return StardewValley.Program.GetSavesFolder(); } }
    }
    public static class Context { public static bool IsWorldReady { get { return true; } } }
}
namespace StardewModdingAPI.Events
{
    public class OneSecondUpdateTickedEventArgs : EventArgs { } public class DayStartedEventArgs : EventArgs { }
    public class TimeChangedEventArgs : EventArgs { public int NewTime { get { return StardewValley.Game1.timeOfDay; } } } public class ReturnedToTitleEventArgs : EventArgs { }
    public interface IModEvents { IGameLoopEvents GameLoop { get; } IDisplayEvents Display { get; } IInputEvents Input { get; } }
    public class RenderedActiveMenuEventArgs : EventArgs { public Microsoft.Xna.Framework.Graphics.SpriteBatch SpriteBatch { get { return null; } } }
    public class ButtonPressedEventArgs : EventArgs { public SButton Button { get { return SButton.MouseLeft; } } }
    public interface IDisplayEvents { event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu; }
    public interface IInputEvents { event EventHandler<ButtonPressedEventArgs> ButtonPressed; }
    public interface IGameLoopEvents
    {
        event EventHandler<OneSecondUpdateTickedEventArgs> OneSecondUpdateTicked; event EventHandler<DayStartedEventArgs> DayStarted;
        event EventHandler<TimeChangedEventArgs> TimeChanged; event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
    }
}
