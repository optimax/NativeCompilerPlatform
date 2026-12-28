program RectCreate;
{ TRect's Create overloads and NormalizeRect (TO-DO-PAS "System.Types: TRect.Create Overloads"), as dcc64 37.0 gives them:
  an empty rectangle at a point; a point, a width and a height, negative ones too; the edges; two corners and a rectangle,
  kept as given or normalized; NormalizeRect of both edge pairs turned inside out and of one; each rectangle's edges, width,
  height and IsEmpty. }

{$APPTYPE CONSOLE}

uses System.Types;

procedure Show(const Name: string; const R: TRect);
begin
  Writeln(Name, ': ', R.Left, ' ', R.Top, ' ', R.Right, ' ', R.Bottom, ' w', R.Width, ' h', R.Height, ' empty ', R.IsEmpty);
end;

var
  R, S: TRect;
  P: TPoint;
begin
  P := TPoint.Create(3, 4);
  Show('origin', TRect.Create(P));
  Show('origin wh', TRect.Create(P, 10, 20));
  Show('origin negative wh', TRect.Create(P, -5, -6));
  Show('edges', TRect.Create(1, 2, 30, 40));
  Show('corners', TRect.Create(TPoint.Create(9, 8), TPoint.Create(1, 2)));
  Show('corners normalized', TRect.Create(TPoint.Create(9, 8), TPoint.Create(1, 2), True));
  Show('corners not normalized', TRect.Create(TPoint.Create(9, 8), TPoint.Create(1, 2), False));
  Show('corners mixed normalized', TRect.Create(TPoint.Create(1, 8), TPoint.Create(9, 2), True));
  R := TRect.Create(50, 60, 10, 20);
  Show('rect', TRect.Create(R));
  Show('rect normalized', TRect.Create(R, True));
  Show('rect not normalized', TRect.Create(R, False));
  S := R;
  S.NormalizeRect;
  Show('NormalizeRect', S);
  S := TRect.Create(5, 1, 2, 7);
  S.NormalizeRect;
  Show('NormalizeRect x only', S);
  S := TRect.Create(1, 7, 5, 2);
  S.NormalizeRect;
  Show('NormalizeRect y only', S);
  S := TRect.Create(TPoint.Create(0, 0), 4, 4);
  Show('zero origin', S);
  Show('point var', TRect.Create(P, P.X, P.Y));
end.

(* Output:
origin: 3 4 3 4 w0 h0 empty TRUE
origin wh: 3 4 13 24 w10 h20 empty FALSE
origin negative wh: 3 4 -2 -2 w-5 h-6 empty TRUE
edges: 1 2 30 40 w29 h38 empty FALSE
corners: 9 8 1 2 w-8 h-6 empty TRUE
corners normalized: 1 2 9 8 w8 h6 empty FALSE
corners not normalized: 9 8 1 2 w-8 h-6 empty TRUE
corners mixed normalized: 1 2 9 8 w8 h6 empty FALSE
rect: 50 60 10 20 w-40 h-40 empty TRUE
rect normalized: 10 20 50 60 w40 h40 empty FALSE
rect not normalized: 50 60 10 20 w-40 h-40 empty TRUE
NormalizeRect: 10 20 50 60 w40 h40 empty FALSE
NormalizeRect x only: 2 1 5 7 w3 h6 empty FALSE
NormalizeRect y only: 1 2 5 7 w4 h5 empty FALSE
zero origin: 0 0 4 4 w4 h4 empty FALSE
point var: 3 4 6 8 w3 h4 empty FALSE
*)
