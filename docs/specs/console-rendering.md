# 游戏画布

## 缩放与坐标

[WindowZoom.Compute](../../Emuera/UI/WindowZoom.cs) 从窗口客户区宽度扣除缩放后的滚动条宽度，得到当前画布宽度。比例取当前画布宽度除以启动画布宽度。每次都从启动值计算逻辑字号和行高，避免连续缩放累积舍入误差。逻辑字号至少为 8，行高至少等于逻辑字号。

例如启动画布宽 800 像素，逻辑字号 16，行高 20。将画布放大到 1,200 像素后，各项取值如下。

| 项目 | 启动时 | 放大后 |
| --- | ---: | ---: |
| 画布宽度 `CLIENTWIDTH` | 800 | 1,200 |
| 当前逻辑字号 `Config.FontSize` | 16 | 24 |
| 当前行高 | 20 | 30 |
| `pos`、`rect` 的 100 单位对应的像素数 | 16 | 24 |
| `GETCONFIG` 读取的基准字号 | 16 | 16 |

`CLIENTHEIGHT` 同样返回当前画布高度。渲染字号由 [FontMetrics](../../Emuera/UI/FontMetrics.cs) 按字体调整，使全角字的前进宽尽量接近 MS Gothic 在同一逻辑字号下的值。因此示例中的逻辑字号 24 不保证实际绘字字号也为 24。

启用窗口缩放时，[MainWindow](../../Emuera/UI/Framework/Forms/MainWindow.cs) 在退出时将变化后的画布尺寸、逻辑字号和行高写回配置。由 `fixed.config` 固定的项目在下次启动时仍采用固定值。

## 文本度量与绘制

- 默认 `TEXTRENDERER` 档使用 GDI 绘字。
- `GRAPHICS` 档由 [GraphicsTextRenderer](../../Emuera/UI/Game/GraphicsTextRenderer.cs) 按 GDI 前进宽排字，包括纯空白节点，绘制使用 GDI+。
- 拖动缩放时使用 GDI+ 绘制预览。预览比例相对于最近一次已提交的布局计算。例如已从 800 放大到 1,200，再拖到 1,500 时，预览比例为 1.25。

几何计算的边界场景见 [WindowZoomTests](../../Emuera.Tests/UI/WindowZoomTests.cs)。
