# 导表工具

从 unityDemo 提取 Gen、Enum 和字段类型规则，按本项目的 ResMgr、BaseInstance 接入。工具源码在 ExcelTool，运行环境为 .NET 9 SDK，依赖 ClosedXML 0.105.0。

## 使用

首次在本目录执行 `导表.bat init`，创建 Excel 输入目录和空白 NameMapping.xlsx。再次执行 init 会报告映射表已存在，不覆盖已有表。

- `导表.bat check`：读取、校验和生成到内存，不写入输出。
- 双击 `导表.bat` 或执行 `导表.bat export`：全量导出 Gen 和 Enum。

首次运行由 dotnet 还原工具依赖。执行脚本会编译导表工具，不会启动 Unity。

路径统一配置在 [ExcelToolConfig.json](ExcelToolConfig.json)，相对路径以 ProjectRoot 为基准；ProjectRoot 相对于此配置文件所在目录。

| 内容 | 路径 |
| --- | --- |
| 普通配置源表 | Tool/Excel/Gen |
| 枚举源表 | Tool/Excel/Enum |
| 名称映射源表 | Tool/Excel/Config/NameMapping.xlsx |
| 生成的 C# | Assets/CharpScript/Config/Generated |
| 生成的数据 | Assets/GameRes/Config |

数据位于 GameRes，沿用现有 GameResAssetProcessor 自动登记 Addressables。生成表类内使用完整资源路径。数据根目录或字段结构改变后，应同时使用本次生成的代码和数据。

每次导出先完整校验所有表，再写出文件。Outputs.json 只记录本工具生成文件的归属，用于删除已移除表的旧输出；不缓存配置数据。此记录须与生成的 C#、bytes 一起提交，以便新克隆的工程也能清理旧输出。不导入参考项目的业务表，不写入 .meta。

## Gen 表格格式

每个 xlsx 的每张工作表都参与导出，表头从 A1 开始。

| 行 | 内容 |
| --- | --- |
| 第 1 行 | 字段名 |
| 第 2 行 | 类型，如 `[string]`、`[int]`、`[FloatRange]` |
| 第 3 行 | 注释 |
| 第 4 行 | 留空或填写 `Client:CSharp`，也接受 `Client` |
| 第 5 行起 | 数据 |

首列为唯一 ID，必须使用 `[string]`。全空数据行不导出；有数据的行必须填写唯一 ID。

支持 int、float、bool、string、FloatRange、命名枚举以及这些类型的 List。boolean、str 分别为 bool、string 的别名。数值和布尔值必须明确填写；float 必须为有限值。string 可以为空，空白 List 表示空列表。

- FloatRange 填写 `max/current/min`，如 `100/80/0`，要求 `min <= current <= max`。
- `[List<FloatRange>]` 可填写 `100/80/0;20/5/0`。
- List 使用分号、逗号、顿号或竖线分隔；不支持嵌套 List、Array、Dictionary。
- 枚举类型填写 `[工作簿名.工作表名_enum]`，使用映射后的 C# 名称。枚举值填写源表枚举项名称，导出时应用名称映射。
- 本版只处理普通表，不接入 ref、SubId、OtherId、ListId、变体表或大表按需读取。

英文合法标识符可直接使用。中文名称在 NameMapping.xlsx 的旧名字、新名字两列登记。映射格式沿用参考工具，支持 A1 指向同目录下一份映射文件的分页格式。不生成默认占位名称。

## Enum 表格格式

第 1 行为表头，从第 2 行开始填写：A 列枚举项名，B 列 int 值，C 列注释。D2 可以留空或填写 `Client:CSharp`。同一工作簿生成一个静态类，每张工作表生成该类中的一个枚举。

名称、字段类型、重复 ID、枚举引用和 FloatRange 不合法时，导出会报错并返回非零退出码。

## Unity 读取

运行端源码位于 Assets/CharpScript/Config，FloatRange 位于 Assets/CharpScript/Framwork。

普通工作簿生成 `<工作簿名>Table` 单例，每张工作表生成 `<工作表名>Row`。例如 RoleConfig.xlsx 内的 RoleGen 表可这样读取：

```csharp
Config.RoleGenRow row = Config.RoleConfigTable.Instance.GetRoleGenRow("1001");
```

首次访问表单例时加载并解析该工作簿的全部工作表。ConfigMgr 通过 ResMgr 的同步接口取得 TextAsset，获取托管字节数组后立即成对释放资源引用。解析后的对象由表单例持有，不依赖源 TextAsset 的生命周期。

- `表单例.Load()`：重新读取当前工作簿，全部解析成功后替换数据。
- `表单例.Destroy()`：清理该表数据并移除单例。
- `Config.ConfigMgr.Instance.Clear()`：销毁所有已加载的表单例。
- `Config.ConfigMgr.Instance.Destroy()`：清理所有表并移除 ConfigMgr 单例。

查询不存在的 ID 会抛出 KeyNotFoundException。运行端按 Unity 主线程调用。FloatRange 是值类型，修改配置的副本不会改动原字段；角色当前生命值等运行状态应从配置复制后独立持有。

本次移植未执行编译、导表或 Unity 运行验证。
