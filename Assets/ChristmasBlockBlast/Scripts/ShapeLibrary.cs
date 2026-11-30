// Extracted from the reference bundle B, D, Y and Re; do not infer shapes from artwork.
using System.Collections.Generic;
namespace ChristmasBlockBlast { public static class ShapeLibrary {
public static readonly Dictionary<string, CellPosition[]> Shapes = new Dictionary<string, CellPosition[]> {
{"Single", new [] {new CellPosition(0,0)}},
{"DominoH", new [] {new CellPosition(0,0),new CellPosition(1,0)}},
{"DominoV", new [] {new CellPosition(0,0),new CellPosition(0,1)}},
{"TrominoH", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0)}},
{"TrominoV", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2)}},
{"CornerTL", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(0,1)}},
{"CornerTR", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(1,1)}},
{"CornerBL", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(1,1)}},
{"CornerBR", new [] {new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1)}},
{"Square2", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1)}},
{"I4H", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0)}},
{"I4V", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(0,3)}},
{"L4_1", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(1,2)}},
{"L4_2", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(0,1)}},
{"L4_3", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(1,1),new CellPosition(1,2)}},
{"L4_4", new [] {new CellPosition(2,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1)}},
{"J4_1", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1)}},
{"J4_2", new [] {new CellPosition(1,0),new CellPosition(1,1),new CellPosition(1,2),new CellPosition(0,2)}},
{"J4_3", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(2,1)}},
{"J4_4", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(1,0)}},
{"T4_1", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(1,1)}},
{"T4_2", new [] {new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(1,2)}},
{"T4_3", new [] {new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1)}},
{"T4_4", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(0,2)}},
{"S4_1", new [] {new CellPosition(1,0),new CellPosition(2,0),new CellPosition(0,1),new CellPosition(1,1)}},
{"S4_2", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(1,1),new CellPosition(2,1)}},
{"S4_3", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(1,2)}},
{"S4_4", new [] {new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(0,2)}},
{"I5H", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0),new CellPosition(4,0)}},
{"I5V", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(0,3),new CellPosition(0,4)}},
{"L5_1", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(2,1),new CellPosition(2,2)}},
{"L5_2", new [] {new CellPosition(2,0),new CellPosition(2,1),new CellPosition(2,2),new CellPosition(1,2),new CellPosition(0,2)}},
{"L5_3", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(1,2),new CellPosition(2,2)}},
{"L5_4", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(0,1),new CellPosition(0,2)}},
{"Rect2x3H", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1)}},
{"Rect2x3V", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(0,2),new CellPosition(1,2)}},
{"Square3", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1),new CellPosition(0,2),new CellPosition(1,2),new CellPosition(2,2)}},
{"L7_1", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(0,3),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0)}},
{"L7_2", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0),new CellPosition(3,1),new CellPosition(3,2),new CellPosition(3,3)}},
{"L7_3", new [] {new CellPosition(0,3),new CellPosition(1,3),new CellPosition(2,3),new CellPosition(3,3),new CellPosition(3,0),new CellPosition(3,1),new CellPosition(3,2)}},
{"L7_4", new [] {new CellPosition(0,0),new CellPosition(0,1),new CellPosition(0,2),new CellPosition(0,3),new CellPosition(1,3),new CellPosition(2,3),new CellPosition(3,3)}},
{"Rect2x4H", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1),new CellPosition(3,1)}},
{"Rect2x4V", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(0,2),new CellPosition(1,2),new CellPosition(0,3),new CellPosition(1,3)}},
{"Square4", new [] {new CellPosition(0,0),new CellPosition(1,0),new CellPosition(2,0),new CellPosition(3,0),new CellPosition(0,1),new CellPosition(1,1),new CellPosition(2,1),new CellPosition(3,1),new CellPosition(0,2),new CellPosition(1,2),new CellPosition(2,2),new CellPosition(3,2),new CellPosition(0,3),new CellPosition(1,3),new CellPosition(2,3),new CellPosition(3,3)}},
};
public static readonly string[] Excluded = {"Single","L7_1","L7_2","L7_3","L7_4"};
public static readonly string[][] Presets = {new [] {"Square3","Square3","T4_1"},new [] {"T4_2","T4_3","T4_4"},new [] {"L7_4","L7_2","Square4"}};
public static readonly CellPosition[] Prefill = {new CellPosition(0,0),new CellPosition(1,1),new CellPosition(2,2),new CellPosition(3,3),new CellPosition(3,2),new CellPosition(3,1),new CellPosition(1,3),new CellPosition(2,3),new CellPosition(7,7),new CellPosition(6,6),new CellPosition(5,5),new CellPosition(4,4),new CellPosition(4,5),new CellPosition(4,6),new CellPosition(6,4),new CellPosition(5,4)};
public static readonly int[] OpeningSkins = {0,0,0,4,4,5,5,5,4,4,0,4,4,5,2,2,4,3,3,6,6,0,0,2,3,5,5,6,0,1,1,0,3,5,5,3,0,1,1,0,2,3,3,3,5,0,0,4,2,1,1,1,5,6,6,4,2,2,2,1,5,5,6,6};
}}