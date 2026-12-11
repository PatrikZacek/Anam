"""Draw the two confirmation learning curves from the audited per-position counts."""

import argparse
import json
from pathlib import Path

from reportlab.graphics import renderSVG
from reportlab.graphics.charts.lineplots import LinePlot
from reportlab.graphics.shapes import Circle, Drawing, Line, Rect, String
from reportlab.lib.colors import HexColor, white


ARMS = ("A", "B", "C")
INK, MUTED, GRID = map(HexColor, ("#18272f", "#465863", "#d9e1e4"))
COLORS = {arm: HexColor(code) for arm, code in zip(ARMS, ("#005957", "#ac5611", "#526d9c"))}
LABELS = {"A": "A   Retained regulator", "B": "B   Reset regulator", "C": "C   Fixed rule"}


def label(d, x, y, text, size=12, *, color=INK, bold=False, align="start"):
    d.add(String(x, y, text, fontName="Helvetica-Bold" if bold else "Helvetica",
                 fontSize=size, fillColor=color, textAnchor=align))


def marker(d, arm, x, y):
    if arm == "A":
        d.add(Circle(x, y, 2.9, strokeColor=white, strokeWidth=.65, fillColor=COLORS[arm]))
    elif arm == "B":
        d.add(Circle(x, y, 4.7, strokeColor=COLORS[arm], strokeWidth=1.45, fillColor=None))
    else:
        d.add(Rect(x - 6, y - 6, 12, 12, strokeColor=COLORS[arm], strokeWidth=1.45, fillColor=None))


def series_style(arm):
    return {"strokeColor": COLORS[arm], "strokeWidth": {"A": 2.0, "B": 1.7, "C": 1.7}[arm],
            "strokeDashArray": {"A": None, "B": [5, 3], "C": [1.2, 3]}[arm]}


def panel(d, left, group):
    width, base, height = 352, 102, 198
    rate_ceiling = .60
    counts, n = group["byPositionErrors"], group["byPositionTrialsPerArm"]
    if n != group["targets"] or n * 8 != group["targetEventsPerArm"] or n != group["histories"] * 4:
        raise ValueError("Inconsistent number of target observations")
    for arm in ARMS:
        if (len(counts[arm]) != 8 or sum(counts[arm]) != group["errors"][arm] or
                any(not isinstance(c, int) or not 0 <= c <= n * rate_ceiling for c in counts[arm])):
            raise ValueError("Invalid position count or insufficient plotting range")
        if any(abs(c / n - r) > 1e-12 for c, r in zip(counts[arm], group["byPositionErrorRate"][arm], strict=True)):
            raise ValueError("Rate/count mismatch")

    bit = "High" if group["sourceAxis"] == 0 else "Low"
    label(d, left, 336, f"{bit} cue bit predicts the outcome", 15, bold=True)
    label(d, left, 315, f"{group['histories']} histories   /   {n} new tasks", 11, color=MUTED)

    for tick in range(0, 61, 10):
        y = base + height * tick / 60
        d.add(Line(left, y, left + width, y, strokeColor=GRID, strokeWidth=.65))
        label(d, left - 12, y - 3.3, f"{tick}%", 10.5, color=MUTED, align="end")
    for position in range(8):
        x = left + position * width / 7
        label(d, x, base - 18, str(position + 1), 11, color=MUTED, align="middle")

    plot = LinePlot()
    plot.x, plot.y, plot.width, plot.height = left, base, width, height
    plot.xValueAxis.valueMin, plot.xValueAxis.valueMax = 1, 8
    plot.yValueAxis.valueMin, plot.yValueAxis.valueMax = 0, rate_ceiling
    plot.xValueAxis.visible = plot.yValueAxis.visible = False
    order = ("C", "B", "A")
    plot.data = [[(i, c / n) for i, c in enumerate(counts[arm], 1)] for arm in order]
    for i, arm in enumerate(order):
        for name, value in series_style(arm).items():
            setattr(plot.lines[i], name, value)
    d.add(plot)
    # Distinct concentric shapes at the exact coordinates remain visible when rates coincide.
    for arm in order:
        for position, count in enumerate(counts[arm]):
            marker(d, arm, left + position * width / 7, base + height * count / n / rate_ceiling)


def make_figure(data):
    groups = sorted(data["confirmation"]["matched"]["strata"], key=lambda g: g["sourceAxis"])
    if [(g["sourceAxis"], g["targetAxis"]) for g in groups] != [(0, 0), (1, 1)]:
        raise ValueError("Expected both matched confirmatory strata")
    d = Drawing(900, 450)
    d.add(Rect(0, 0, d.width, d.height, fillColor=white, strokeColor=None))
    label(d, 24, 416, "Prediction errors while learning a new task", 24, bold=True)
    label(d, 24, 393, "Observed error rate at each prediction, before its outcome was revealed", 13, color=MUTED)
    for x, arm in zip((24, 242, 444), ARMS):
        d.add(Line(x, 367, x + 34, 367, **series_style(arm)))
        marker(d, arm, x + 17, 367)
        label(d, x + 42, 363, LABELS[arm], 12)
    panel(d, 68, groups[0])
    panel(d, 504, groups[1])
    label(d, 452, 59, "Prediction number within the new task", 13, align="middle")
    label(d, 24, 28, "Each position pools four target tasks per history. Coincident symbols show identical error rates.",
          11, color=MUTED)
    return d, groups


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("acceptance", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--preview", type=Path, help="optional PNG for visual inspection")
    args = parser.parse_args()
    drawing, groups = make_figure(json.loads(args.acceptance.read_bytes()))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    svg = renderSVG.drawToString(drawing)
    with args.output.open("x", encoding="utf-8", newline="\n") as out:
        out.write(svg)
    if args.preview:
        from reportlab.graphics import renderPDF
        import pypdfium2
        with pypdfium2.PdfDocument(renderPDF.drawToString(drawing)) as document:
            document[0].render(scale=1.25).to_pil().save(args.preview)
    for group in groups:
        print(f"Axis {group['sourceAxis']}, n={group['byPositionTrialsPerArm']} per position, "
              f"errors {group['errors']}")


if __name__ == "__main__":
    main()
