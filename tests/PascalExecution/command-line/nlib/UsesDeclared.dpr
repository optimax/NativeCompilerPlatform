program UsesDeclared;
{ Shapes.Declared from its .nlib (TO-DO-PAS "Native Pascal: A Unit's .nlib Declarations of Format 3.0"): its constructor's
  maker, now in the unit's code too, joined with the program's; its defaults, out and var parameters, properties, class
  methods, set and open array parameters, constants and typed constant. }

{$APPTYPE CONSOLE}

uses
  Shapes.Declared;

var
  Shape: TShape;
  Text: string;
  Point: TPointRec;
begin
  Shape := TShape.Create('tri');
  try
    Shape.Describe(Text);
    Writeln(Text, ' ', Shape.Sides, ' ', Shape[4], ' ', Shape.Corner, ' ', Shape.Area:0:1, ' ', KindName(Shape.Kind));
    Shape.Sides := 5;
    Point.X := 1;
    Point.Y := 2;
    Shape.Grow(Point);
    Shape.Paint([ckBlue, ckRed]);
    Writeln(Point.X, ' ', Point.Y, ' ', Counter, ' ', TShape.Made, ' ', TShape.Named, ' ', Total([1, 2, 3]), ' ', MaxShapes, ' ', Version, ' ', KindName);
  finally
    Shape.Free;
  end;
end.
