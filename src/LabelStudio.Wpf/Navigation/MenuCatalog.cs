using System.Collections.Generic;

namespace LabelStudio.Presentation.Navigation
{
    public sealed class MenuRouteDefinition
    {
        public MenuRouteDefinition(string key, string title, string subtitle, string glyph, string group)
        {
            Key = key;
            Title = title;
            Subtitle = subtitle;
            Glyph = glyph;
            Group = group;
        }

        public string Key { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public string Glyph { get; }
        public string Group { get; }
    }

    public static class MenuCatalog
    {
        public const string Home = "home";
        public const string Designer = "designer";
        public const string Printer = "printer";

        public static IReadOnlyList<MenuRouteDefinition> Routes { get; } = new[]
        {
            new MenuRouteDefinition(Home, "首页", "工作台概览与快捷入口", "\uE80F", "工作台"),
            new MenuRouteDefinition(Designer, "标签设计", "拖拽排版、绑定字段并保存模板", "\uE7C3", "标签业务"),
            new MenuRouteDefinition(Printer, "标签打印", "加载模板与 Excel 数据后批量打印", "\uE749", "标签业务")
        };
    }
}
