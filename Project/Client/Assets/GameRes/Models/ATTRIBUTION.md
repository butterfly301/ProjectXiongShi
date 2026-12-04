# Model Attribution

下载于 poly.pizza，2025-11-05。均为 Unity glTFast 可直接导入的 .glb 格式。

## CampusBuildings（宿舍楼/教学楼候选）

| 文件 | 来源模型 | 作者 | 许可 |
|---|---|---|---|
| building-large-01.glb | Large Building (https://poly.pizza/m/ppwtREejXg) | Kenney | CC0 1.0 |
| building-large-02.glb | Large Building (https://poly.pizza/m/3IhrYZp6tP) | Kenney | CC0 1.0 |
| building-big-01.glb | Big Building (https://poly.pizza/m/AVCS8jUd2l) | Quaternius | CC0 1.0 |

## Signage（宣传栏/易拉宝等海报展示模型）

| 文件 | 来源模型 | 作者 | 许可 |
|---|---|---|---|
| bulletin-board.glb | Bulletin board (https://poly.pizza/m/2CvK24vFhUK) | Poly by Google | CC-BY 4.0 |
| park-info-board.glb | Park Info Board (https://poly.pizza/m/KUjDbhPG3K) | e1 | CC-BY 4.0 |
| message-board.glb | MessageBoard (https://poly.pizza/m/QQfcQ7sLwI) | FrostWell Studio | CC-BY 4.0 |
| ad-board.glb | Ad Board (https://poly.pizza/m/8G0qJ84VDS) | Uykucukoala | CC0 1.0 |
| rollup-banner.glb | Banner (https://poly.pizza/m/svYG8KZxjq) | Quaternius | CC0 1.0 |
| banner-wall.glb | Banner Wall (https://poly.pizza/m/dQjx8fBjIl) | Quaternius | CC0 1.0 |

> CC-BY 4.0 模型需在发行版署名credits中保留作者信息（如打包游戏内的 credits 页面）。
> 海报内容本身建议用 Quad + 贴图覆盖在这些模型的面板上，便于批量更换中文海报。

## Obstacles（跑道障碍物）

下载于 poly.pizza，2026-11-07。三件均按 `Docs/美术清单.md` 的交付约定做了归一化与改造，**属于原模型的修改版本（derivative work）**，按 CC-BY 要求在此标明改动。

| 文件 | 来源模型 | 作者 | 许可 | 改动说明 |
|---|---|---|---|---|
| football.glb | Football (https://poly.pizza/m/tDblqBpmOZ) | Zsky | CC-BY 3.0 | 球心归到模型原点，直径归一为 1（实测 0.97×1.00×0.92，低模球极点略扁）；白面提到 0.95、黑面压到 0.05，平面着色；保留 UV。116 面。 |
| leaf-pile.glb | InktobVR Day01 Maple Leaf (https://poly.pizza/m/eWOUE6C8tZT) | Kamylle B. Grenier | CC-BY 3.0 | 原模型是一道风吹飘落的叶子弧线，按质心聚类还原出 56 片单片叶子，用 PCA 拟合平面逐片压平，重排为贴地叶堆。XZ 归一 1×1、中心在原点、底面 Z=0；改色为黄/金黄/枯橙三色。1672 面。 |
| banana-peel.glb | Banana Peeled (https://poly.pizza/m/39KBQGgbPw_) | Sean Tarrant | CC-BY 3.0 | 原模型是剥开一半、直立带果肉的香蕉。切掉未剥的上半段与果肉，只留外翻的皮，压平并按径向给边缘轻微上翘，加 0.018 实体厚度。XZ 归一、底面贴地。2004 面。 |

> 三件均为独立网格、单位缩放、原点居中，可直接替换预制体的视觉子节点。
> 足球按项目脚本约定保持球心在原点，摆放时需抬到 `y = 半径` 高度，否则会有一半埋进地面。

