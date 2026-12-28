program BooleanByteTypecastWrites;
{ Byte(B) := X of a Boolean B, and ShortInt(B), AnsiChar(B), an enumeration's and ByteBool(B) of one byte, write the byte,
  as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: Byte(B) := X of a Boolean Lowered, as dcc64"): in a routine's local,
  a value and a var parameter, a record's, an object's and an array's element, a global, a method's field, a unit's
  routine and the main block, Inc(Byte(B)) too. Each line writes what both compilers give: the byte read back through a
  pointer, if, not, <> False and the Boolean written. Where the byte is neither 0 nor 1, dcc64's Boolean keeps it, so that
  its Ord(B) and Byte(B) are the byte and B = True is FALSE; npas's reads as True, Ord(B) and Byte(B) 1 and B = True TRUE
  (the user's answer to "Native Pascal: A Boolean Holding a Byte Other Than 0 or 1"; the Language Reference's section 16,
  item 17), so the program writes Ord(B) only where the byte is 0 or 1. The same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  BooleanByteTypecastWritesUnit;

type
  TE = (eA, eB, eC);
  TRec = record
    X: Integer;
    B: Boolean;
  end;
  TObj = class
    B: Boolean;
    procedure M;
  end;

var
  GB: Boolean;
  GR: TRec;
  GArr: array[0..1] of Boolean;

procedure Show(const What: string; var B: Boolean);
begin
  Write(What, ': byte ', PByte(@B)^, ' if ');
  if B then Write('yes') else Write('no');
  Write(' not ', not B, ' <> ', B <> False, ' str ', B);
  if PByte(@B)^ <= 1 then Write(' Ord ', Ord(B), ' Byte ', Byte(B), ' =True ', B = True);
  WriteLn;
end;

procedure TObj.M;
begin
  Byte(B) := 6;
  Show('method field', B);
  Byte(Self.B) := 0;
  Show('method Self', B);
end;

procedure Local;
var
  B: Boolean;
begin
  Byte(B) := 5;
  Show('local', B);
  ShortInt(B) := -1;
  Show('ShortInt', B);
  AnsiChar(B) := 'A';
  Show('AnsiChar', B);
  TE(B) := eC;
  Show('enumeration', B);
  ByteBool(B) := True;
  Show('ByteBool', B);
  Byte(B) := 0;
  Show('zero', B);
  Byte(B) := 1;
  Show('one', B);
end;

procedure ValueParameter(B: Boolean);
begin
  Byte(B) := 7;
  Show('value parameter', B);
end;

procedure VarParameter(var B: Boolean);
begin
  Byte(B) := 8;
end;

procedure Parts;
var
  R: TRec;
  O: TObj;
  I: Integer;
begin
  Byte(R.B) := 9;
  Show('record', R.B);
  O := TObj.Create;
  O.M;
  Byte(O.B) := 10;
  Show('object', O.B);
  O.Free;
  I := 1;
  Byte(GArr[I]) := 11;
  Show('array', GArr[I]);
  Byte(GArr[0]) := 0;
  Show('array zero', GArr[0]);
end;

var
  MB: Boolean;
  X: Byte;
begin
  Local;
  ValueParameter(False);
  VarParameter(MB);
  Show('var parameter', MB);
  Parts;
  Byte(GB) := 3;
  Show('global', GB);
  Byte(GR.B) := 4;
  Show('global record', GR.B);
  X := 13;
  Byte(MB) := X;
  Show('main', MB);
  Inc(Byte(MB));
  Show('main Inc', MB);
  Dec(Byte(MB), 14);
  Show('main Dec', MB);
  UnitByte(12, X, GB, MB);
  WriteLn('unit: byte ', X, ' <> ', GB, ' if ', MB);
end.

(* Output:
local: byte 5 if yes not FALSE <> TRUE str TRUE
ShortInt: byte 255 if yes not FALSE <> TRUE str TRUE
AnsiChar: byte 65 if yes not FALSE <> TRUE str TRUE
enumeration: byte 2 if yes not FALSE <> TRUE str TRUE
ByteBool: byte 255 if yes not FALSE <> TRUE str TRUE
zero: byte 0 if no not TRUE <> FALSE str FALSE Ord 0 Byte 0 =True FALSE
one: byte 1 if yes not FALSE <> TRUE str TRUE Ord 1 Byte 1 =True TRUE
value parameter: byte 7 if yes not FALSE <> TRUE str TRUE
var parameter: byte 8 if yes not FALSE <> TRUE str TRUE
record: byte 9 if yes not FALSE <> TRUE str TRUE
method field: byte 6 if yes not FALSE <> TRUE str TRUE
method Self: byte 0 if no not TRUE <> FALSE str FALSE Ord 0 Byte 0 =True FALSE
object: byte 10 if yes not FALSE <> TRUE str TRUE
array: byte 11 if yes not FALSE <> TRUE str TRUE
array zero: byte 0 if no not TRUE <> FALSE str FALSE Ord 0 Byte 0 =True FALSE
global: byte 3 if yes not FALSE <> TRUE str TRUE
global record: byte 4 if yes not FALSE <> TRUE str TRUE
main: byte 13 if yes not FALSE <> TRUE str TRUE
main Inc: byte 14 if yes not FALSE <> TRUE str TRUE
main Dec: byte 0 if no not TRUE <> FALSE str FALSE Ord 0 Byte 0 =True FALSE
unit: byte 12 <> TRUE if TRUE
*)
