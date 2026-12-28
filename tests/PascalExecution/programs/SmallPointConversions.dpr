program SmallPointConversions;

{$APPTYPE CONSOLE}

{ System.Types' TPoint converted from a TSmallPoint implicitly and to one explicitly (TO-DO-PAS "Native Pascal:
  System.Types' TPoint From a TSmallPoint"), as the VCL writes FTrackPos := SmallPoint(GetMessagePos): assigned, given as
  an argument, stored in a field and an element, compared, cast both ways, a coordinate beyond SmallInt's range clamped
  to it. The output is dcc64's, built with Delphi's units. }

uses
  System.Types;

procedure Show(const Name: string; const P: TPoint);
begin
  Writeln(Name, ' ', P.X, ' ', P.Y);
end;

procedure ShowSmall(const Name: string; const S: TSmallPoint);
begin
  Writeln(Name, ' ', S.x, ' ', S.y);
end;

function Twice(const P: TPoint): TPoint;
begin
  Result := Point(P.X * 2, P.Y * 2);
end;

procedure Clamp(X, Y: Integer);
var
  S: TSmallPoint;
begin
  S := TSmallPoint(Point(X, Y));
  Writeln(X, ' ', Y, ' -> ', S.x, ' ', S.y);
end;

type
  THolder = record
    Pos: TPoint;
  end;

var
  P: TPoint;
  S: TSmallPoint;
  H: THolder;
  Points: array[0..1] of TPoint;
begin
  S := SmallPoint(120, -40);
  P := S;
  Show('assigned', P);
  Show('argument', S);
  Show('call', Twice(S));
  P := TPoint(S);
  Show('cast', P);
  H.Pos := SmallPoint($00500030);
  Show('field', H.Pos);
  Points[1] := SmallPoint(-1, 32767);
  Show('element', Points[1]);
  Writeln('equal ', P = TPoint(SmallPoint(120, -40)), ' ', TPoint(S) = Point(120, -40));
  S := TSmallPoint(Point(300, -7));
  ShowSmall('explicit', S);
  P := Point(5, 6) + TPoint(SmallPoint(1, 2));
  Show('sum', P);
  Writeln('sizes ', SizeOf(TPoint), ' ', SizeOf(TSmallPoint));
  Clamp(32767, -32768);
  Clamp(32768, -32769);
  Clamp(65536, -65536);
  Clamp(MaxInt, -MaxInt - 1);
  Clamp(0, 1);
end.

(* Output:
assigned 120 -40
argument 120 -40
call 240 -80
cast 120 -40
field 48 80
element -1 32767
equal TRUE TRUE
explicit 300 -7
sum 6 8
sizes 8 4
32767 -32768 -> 32767 -32768
32768 -32769 -> 32767 -32768
65536 -65536 -> 32767 -32768
2147483647 -2147483648 -> 32767 -32768
0 1 -> 0 1
*)
