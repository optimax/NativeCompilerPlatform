program BooleanOtherBytes;
{ A Boolean whose byte a pointer, an absolute variable, a variant part, Move or FillChar sets to a value other than 0 or 1
  (TO-DO-PAS "Native Pascal: A Boolean Holding a Byte Other Than 0 or 1", the user's answer (a)) reads as True wherever it
  is read: Ord 1, = True TRUE, if, not, and, or, xor, a case, Byte() and Integer() 1, written TRUE, the same at -O0 and
  -O2, in locals, parameters, globals, records, objects and arrays. A byte 0 reads as False. dcc64 37.0 keeps the byte
  instead (the Language Reference's section 16, item 17): its program writes "Ord 2 =True FALSE =False FALSE if yes not
  FALSE and TRUE or TRUE xor TRUE case ? <> TRUE Byte 2 Integer 2 str TRUE" for the first line, each line with its byte
  (2, 4, 0, 6, 8, 10, 3, 3, 5, 7, 9, 11, 11, 12, 13, 13, 14, 15, 16) in Ord, Byte and Integer, "=True FALSE", "xor TRUE" and
  "case ?" where the byte is neither 0 nor 1, then "count 3" and "assigned 4"; the lines of the byte 0 are its too. }

{$APPTYPE CONSOLE}

type
  TOverlay = record
    case Integer of
      0: (Bt: Byte);
      1: (B: Boolean);
  end;
  TPlain = record
    X: Integer;
    B: Boolean;
  end;
  PPlain = ^TPlain;
  TObj = class
    B: Boolean;
  end;

var
  GB: Boolean;
  GBt: Byte;
  GA: Boolean absolute GBt;
  GArr: array[0..2] of Boolean;
  GDyn: array of Boolean;

procedure Show(const What: string; B: Boolean);
var
  K: string;
begin
  case B of
    False: K := 'F';
    True: K := 'T';
  else
    K := '?';
  end;
  Write(What, ': Ord ', Ord(B), ' =True ', B = True, ' =False ', B = False, ' if ');
  if B then Write('yes') else Write('no');
  Write(' not ', not B, ' and ', B and True, ' or ', B or False, ' xor ', B xor True, ' case ', K);
  WriteLn(' <> ', B <> False, ' Byte ', Byte(B), ' Integer ', Integer(B), ' str ', B);
end;

procedure ThroughVar(const What: string; var B: Boolean);
begin
  Show(What, B);
end;

procedure RecordValue(const What: string; R: TPlain);
begin
  Show(What, R.B);
end;

procedure Locals;
var
  B: Boolean;
  Bt: Byte;
  A: Boolean absolute Bt;
  R, Copied: TOverlay;
  Arr, ArrCopy: array[0..1] of Boolean;
begin
  B := False;
  PByte(@B)^ := 2;
  Show('local through a pointer', B);
  Bt := 4;
  Show('local absolute', A);
  Bt := 0;
  Move(Bt, B, 1);
  Show('local moved 0', B);
  Bt := 6;
  Move(Bt, B, 1);
  Show('local moved 6', B);
  FillChar(B, 1, 8);
  Show('local filled 8', B);
  PByte(@B)^ := 10;
  ThroughVar('local as a var', B);
  R.Bt := 3;
  Show('local variant', R.B);
  Copied := R;
  Show('local record copied', Copied.B);
  Arr[0] := False;
  PByte(@Arr[1])^ := 5;
  ArrCopy := Arr;
  Show('local array copied', ArrCopy[1]);
end;

var
  P: PPlain;
  O: TObj;
  Bt: Byte;
  I: Integer;
  Plain: TPlain;
begin
  Locals;
  GB := False;
  PByte(@GB)^ := 7;
  ThroughVar('global through a pointer', GB);
  GBt := 9;
  Show('global absolute', GA);
  New(P);
  P^.B := False;
  PByte(@P^.B)^ := 11;
  Show('heap record', P^.B);
  RecordValue('record by value', P^);
  Dispose(P);
  O := TObj.Create;
  PByte(@O.B)^ := 12;
  Show('object field', O.B);
  O.Free;
  PByte(@GArr[1])^ := 13;
  Show('array element', GArr[1]);
  SetLength(GDyn, 2);
  PByte(@GDyn[1])^ := 13;
  Show('dynamic array element', GDyn[1]);
  Bt := 14;
  Show('pointer cast', PBoolean(@Bt)^);
  Plain.B := False;
  PByte(@Plain.B)^ := 15;
  Show('global record', Plain.B);
  Bt := 16;
  Show('typecast', Boolean(Bt));
  I := 0;
  for Bt := 0 to 3 do
    if PBoolean(@Bt)^ then Inc(I);
  WriteLn('count ', I);
  GB := PBoolean(@Bt)^;
  WriteLn('assigned ', Ord(GB));
end.

(* Output:
local through a pointer: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local absolute: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local moved 0: Ord 0 =True FALSE =False TRUE if no not TRUE and FALSE or FALSE xor TRUE case F <> FALSE Byte 0 Integer 0 str FALSE
local moved 6: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local filled 8: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local as a var: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local variant: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local record copied: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
local array copied: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
global through a pointer: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
global absolute: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
heap record: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
record by value: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
object field: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
array element: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
dynamic array element: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
pointer cast: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
global record: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
typecast: Ord 1 =True TRUE =False FALSE if yes not FALSE and TRUE or TRUE xor FALSE case T <> TRUE Byte 1 Integer 1 str TRUE
count 3
assigned 1
*)
