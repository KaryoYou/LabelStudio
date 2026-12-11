namespace LabelStudio.Presentation.Services
{
    public interface IDialogService
    {
        string OpenFile(string title, string filter);
        string SaveFile(string title, string filter, string defaultFileName);
        string SelectFolder(string description);
        void Info(string message, string title = "提示");
        void Warning(string message, string title = "提示");
        void Error(string message, string title = "错误");
        bool Confirm(string message, string title = "确认");
    }
}
