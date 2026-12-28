unit Geometry;
{ Points, for the program Correct: a record with a method, routines, a variable set in the initialization, and a call
  qualified by the name of the unit it uses. Written for these checks. }

interface

uses
  Registry;

type
  TPoint = record
    X, Y: Double;
    function Length: Double;
  end;

function Distance(const A, B: TPoint): Double;
function Format(Value: Double): string;

var
  Origin: TPoint;

implementation

function TPoint.Length: Double;
begin
  Result := Sqrt(X * X + Y * Y);
end;

function Distance(const A, B: TPoint): Double;
var
  D: TPoint;
begin
  D.X := A.X - B.X;
  D.Y := A.Y - B.Y;
  Result := D.Length;
end;

function Format(Value: Double): string;
begin
  Result := Registry.Describe(Trunc(Value));
end;

initialization
  Origin.X := 0;
  Origin.Y := 0;
end.
