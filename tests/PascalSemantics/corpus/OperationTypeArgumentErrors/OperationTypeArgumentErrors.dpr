program OperationTypeArgumentErrors;
{ Integer operations of a Byte or a Word that give a generic routine's type parameter 0..2147483647, as dcc64 37.0 gives it
  (TO-DO-PAS "Native Pascal: A Byte Expression's Type Given to a Type Parameter as dcc64's"): beside an Integer, a Byte, the
  constants 5 and 300 (0..127 and 0..32767), in a call's arguments and in a bracketed list, E2532 at the call, and B or 300,
  a 0..32767, beside a Word. Two such operations, one beside 70000 (0..2147483647 too), B or W beside a Word, B or 300
  beside 300, and B - 1, an Integer, beside an Integer, are one type. }

{$APPTYPE CONSOLE}

type
  TUtil = class
    class procedure Two<T>(const X, Y: T);
    class procedure Elem<T>(const A: array of T);
  end;

class procedure TUtil.Two<T>(const X, Y: T);
begin
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
end;

var
  B: Byte;
  W: Word;
  I: Integer;

begin
  B := 5;
  W := 7;
  I := 1;
  TUtil.Two(I, B + 1);
  TUtil.Two(B + 1, B);
  TUtil.Two(B, B + 1);
  TUtil.Two(B + 1, 5);
  TUtil.Two(5, B + 1);
  TUtil.Two(B + 1, 300);
  TUtil.Two(B or 300, W);
  TUtil.Elem([B + 1, 5]);
  TUtil.Elem([5, B + 1]);
  TUtil.Two(B + 1, 70000);
  TUtil.Two(70000, B + 1);
  TUtil.Two(B + 1, W * 2);
  TUtil.Two(B or W, W);
  TUtil.Two(B or 300, 300);
  TUtil.Elem([B + 1, W * 2]);
  TUtil.Two(I, B - 1);
end.
