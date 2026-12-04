using System.Text;
using System.Globalization;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if(args.Length != 2 || args[0] is not ("init" or "check" or "export"))
        {
            Console.Error.WriteLine("用法：ExcelTool init|check|export <ExcelToolConfig.json>");
            return 2;
        }

        try
        {
            ToolConfig config = ToolConfig.Load(args[1]);
            if(args[0] == "init")
            {
                Directory.CreateDirectory(config.Resolve(config.GenInput));
                Directory.CreateDirectory(config.Resolve(config.EnumInput));
                Names.Create(config.Resolve(config.NameMapping));
                Console.WriteLine("Excel 输入目录和名称映射表已创建。");
                return 0;
            }

            Exporter exporter = new Exporter(config);
            exporter.Run(args[0] == "export");
            Console.WriteLine(args[0] == "export" ? "导出完成。" : "检查完成，未写入输出。");
            return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }
}
