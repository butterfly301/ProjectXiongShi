---
status: accepted
---

# 数值硬编码到脚本，不建配置表

原方案要求所有数值落入 `Assets/CharpScript/Config/` 配置表，由 `ConfigMgr` 统一加载。实际工程里配表体系只有 `ConfigMgr`、`ConfigTable`、`ConfigRow`、`IConfigTable` 四个框架文件，从未生成过任何一张实际表，导表工具也随旧系统一并移出仓库。本作是单局短流程小游戏，数值总量小、迭代频繁，配表的构建与校验成本高于收益。

因此决定放弃配置表：初始生命值、跑速曲线、障碍与骑车同学密度、判定区距离、无敌帧时长与人车抛飞参数，直接以常量或序列化字段声明在对应脚本开头。

## Consequences

- `ConfigMgr`、`ConfigTable`、`ConfigRow`、`IConfigTable` 与导表工具不再参与新玩法，数值改动通过改脚本并重新编译生效。
- 序列化字段可在 Inspector 中直接试数值，常量适合不随场景变化的参数。
- 文档继续只写机制与边界，数值以脚本为唯一来源，不在 `Docs/` 内重复记录。
