program UsedUnitOverloadTies;

{ A routine of the program, or of a used unit, beside a used unit's of its signature, all declared overload (TO-DO-PAS
  "Native Pascal: A Program's Overload Beside a Used Unit's of One Signature"): neither hides the other, as dcc64 37.0
  finds them, and a call both take alike is E2251 (the program's Max and Min of two Integers beside System.Math's for
  two Integers, an Integer and a constant, a constant only an Integer holds; X of an Integer in two used units; UQ of an
  Integer beside a used unit's), where a call another overload takes better is not (Max(3, 5) Math's of two ShortInts,
  X of a string, UQ of a string). }

{$APPTYPE CONSOLE}

uses
  Math, UsedUnitOverloadTiesA, UsedUnitOverloadTiesB;

function Max(const A, B: Integer): Integer; overload; begin Result := -1; end;
function Min(const A, B: Integer): Integer; overload; begin Result := -1; end;
procedure UQ(N: Integer); overload; begin end;

var
  I, J: Integer;
begin
  I := Max(I, J);
  I := Max(I, 5);
  I := Max(100000, 5);
  I := Min(I, J);
  I := Max(3, 5);
  X(I);
  X('a');
  UQ(I);
  UQ('a');
end.
