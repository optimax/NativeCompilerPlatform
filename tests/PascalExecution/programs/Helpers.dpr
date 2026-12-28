program Helpers;
{ Helpers: a class helper's methods and properties on an object, calling the class's members and reaching a field; of
  the class helpers of one class in scope, the nearest alone applying with the helper it descends from (dcc64's rule),
  a farther one's members where it is still the nearest, in a routine declared before the nearer; overloads of one
  helper told apart by their parameters; a helper's method found before the class's own of that name; a class's helper
  before its ancestor's, and the ancestor's helper on a descendant's object; a helper descending from another; a record
  helper changing its record through Self; a helper of an enumeration; class and static methods of helpers, on the
  type; and SysUtils' helpers of string and Integer (TStringHelper, TIntegerHelper) on variables, results and
  constants. }
uses
  SysUtils;

type
  TCounter = class
    Count: Integer;
    procedure Bump;
    function Describe: string;
  end;

  TLoudCounter = class(TCounter)
  end;

  TCounterHelper = class helper for TCounter
    procedure BumpTwice;
    function Doubled: Integer;
    function Describe: string;
    function Pick(Value: Integer): string; overload;
    function Pick(const Value: string): string; overload;
    function Twice: Integer;
    property Double: Integer read Doubled;
  end;

  TLoudHelper = class helper for TLoudCounter
    function Twice: Integer;
  end;

  TPoint = record
    X, Y: Integer;
  end;

  TPointHelper = record helper for TPoint
    procedure Move(DX, DY: Integer);
    function Sum: Integer;
    class function Origin: TPoint; static;
  end;

  TColor = (Red, Green, Blue);

  TColorHelper = record helper for TColor
    function Name: string;
    function Next: TColor;
  end;

procedure TCounter.Bump;
begin
  Inc(Count);
end;

function TCounter.Describe: string;
begin
  Result := 'counter';
end;

procedure TCounterHelper.BumpTwice;
begin
  Bump;
  Self.Bump;
end;

function TCounterHelper.Doubled: Integer;
begin
  Result := Count * 2;
end;

function TCounterHelper.Describe: string;
begin
  Result := 'helped counter at ' + IntToStr(Count);
end;

function TCounterHelper.Pick(Value: Integer): string;
begin
  Result := 'integer ' + Value.ToString;
end;

function TCounterHelper.Pick(const Value: string): string;
begin
  Result := 'string ' + Value;
end;

function TCounterHelper.Twice: Integer;
begin
  Result := Count * 2;
end;

function TLoudHelper.Twice: Integer;
begin
  Result := Count * 20;
end;

procedure TPointHelper.Move(DX, DY: Integer);
begin
  X := X + DX;
  Self.Y := Self.Y + DY;
end;

function TPointHelper.Sum: Integer;
begin
  Result := X + Y;
end;

class function TPointHelper.Origin: TPoint;
begin
  Result.X := 0;
  Result.Y := 0;
end;

function TColorHelper.Name: string;
begin
  case Self of
    Red: Result := 'red';
    Green: Result := 'green';
  else
    Result := 'blue';
  end;
end;

function TColorHelper.Next: TColor;
begin
  if Self = Blue then Result := Red else Result := Succ(Self);
end;

{ TCounterHelper is the nearest helper of TCounter here: TCounterExtras and TCounterMore come later. }
procedure UseFirstHelper(Counter: TCounter);
begin
  Counter.Bump;
  Counter.BumpTwice;
  WriteLn(Counter.Count, ' ', Counter.Doubled, ' ', Counter.Double, ' ', Counter.Describe);
  Write(Counter.Pick(5), ', ', Counter.Pick('five'), ', ', Counter.Twice, ', ');
end;

procedure UseLoud;
var
  Loud: TLoudCounter;
begin
  Loud := TLoudCounter.Create;
  Loud.Bump;
  WriteLn('loud ', Loud.Twice, ' ', Loud.Doubled, ' ', TCounter(Loud).Twice);
  Loud.Free;
end;

type
  TCounterExtras = class helper for TCounter
    procedure Reset;
    function Describe: string;
  end;

  TCounterMore = class helper(TCounterExtras) for TCounter
    function Thrice: Integer;
  end;

procedure TCounterExtras.Reset;
begin
  Count := 0;
end;

function TCounterExtras.Describe: string;
begin
  Result := 'extra counter at ' + IntToStr(Count);
end;

function TCounterMore.Thrice: Integer;
begin
  Result := Count * 3;
end;

function Greeting: string;
begin
  Result := '  Hello, Helpers  ';
end;

var
  Counter: TCounter;
  Point: TPoint;
  Color: TColor;
  S: string;
  N: Integer;
begin
  Counter := TCounter.Create;
  UseFirstHelper(Counter);
  WriteLn(Counter.Thrice, ', ', Counter.Describe);
  Counter.Reset;
  WriteLn('reset ', Counter.Count);
  Counter.Free;

  UseLoud;

  Point := TPoint.Origin;
  Point.Move(3, 4);
  Point.Move(1, 1);
  WriteLn('point ', Point.X, ',', Point.Y, ' ', Point.Sum);

  Color := Green;
  WriteLn('color ', Color.Name, ' ', Color.Next.Name, ' ', Blue.Next.Name);

  S := 'Native Pascal';
  WriteLn(S.Length, ' ', S.ToUpper, ' ', S.ToLower, ' ', S.Contains('Pas'), ' ', S.Contains('pas'));
  WriteLn(S.StartsWith('Nat'), ' ', S.EndsWith('cal'), ' ', S.IndexOf('Pascal'), ' ', S.IndexOf('x'), ' ', S.Chars[0], S.Chars[7]);
  WriteLn('[', S.Substring(7), '] [', S.Substring(0, 6), '] [', Greeting.Trim, '] ', Greeting.Length, ' ', ''.IsEmpty, ' ', S.IsEmpty);
  N := 42;
  WriteLn(N.ToString, ' ', (N * 2).ToString, ' ', Integer.ToString(-7), ' ', Integer.Parse(' 123') + 1, ' ', '-15'.ToInteger, ' ', N.ToBoolean);
  try
    N := 'abc'.ToInteger;
  except
    on E: EConvertError do WriteLn(E.Message);
  end;
end.
(* Output:
3 6 6 helped counter at 3
integer 5, string five, 6, 9, extra counter at 3
reset 0
loud 20 2 2
point 4,5 9
color green blue red
13 NATIVE PASCAL native pascal TRUE FALSE
TRUE TRUE 7 -1 NP
[Pascal] [Native] [Hello, Helpers] 18 TRUE FALSE
42 84 -7 124 -15 TRUE
'abc' is not a valid integer value
*)
