# 外部素材来源

## smartphone.fbx

| 项目 | 内容 |
| --- | --- |
| 作者 | Grab3D |
| 来源 | https://grab3d.net/models/6172/smartphone.html |
| 许可 | CC0 1.0 公共领域贡献，可商用、可修改、可不署名 |
| 原始规格 | 4294 三角面，机身 11.7 × 7.2 × 1.0 cm，2048 PBR 贴图 |
| 本工程用途 | `CampusPhone.fbx` 的几何来源，由此得到的文件沿用 CC0 |

构建脚本保留几何，减面到 900，弃用原贴图与 UV，改用 `PhoneBody`、`PhoneScreen` 两个纯色材质，与项目调色板一致。脚本见 `Project/Tools/art/build_phone.py`。

