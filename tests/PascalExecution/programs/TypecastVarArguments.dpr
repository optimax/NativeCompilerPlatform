program TypecastVarArguments;
{ A variable's typecast given to a var or an out parameter of the cast's type, and written through it, as dcc64 37.0
  passes it, the variable's address (TO-DO-PAS "Native Pascal: A Typecast as a var Argument"): objects, pointers and
  class references cast to each other (SetObject(TObject(P)), MakeChild(TChild(B)), SetPointer(Pointer(O)),
  SetClass(TClass(CR))), integers and characters of one size (SetInt(Integer(C)), SetWord(Word(Ch)), SetByte(Byte(S))),
  an integer and an object or a pointer of 8 bytes, a record of another record's size; written as places too
  (Cardinal(I) := N, TObject(P) := O, Pointer(O) := P). In a routine's locals, a method's fields, a unit's routine and the
  main block's globals. Its expected output is dcc64's; neither compiler warns of a variable given so. }

{$APPTYPE CONSOLE}

uses
  TypecastVarArgumentsUnit;

type
  TBase = class
    function Name: string; virtual;
  end;
  TChild = class(TBase)
    function Name: string; override;
  end;
  TBaseClass = class of TBase;
  TPair = record
    A, B: Integer;
  end;
  TLoHi = record
    Lo, Hi: Integer;
  end;

  THolder = class
    Obj: TBase;
    Count: Cardinal;
    procedure Fill;
  end;

function TBase.Name: string;
begin
  Result := 'base';
end;

function TChild.Name: string;
begin
  Result := 'child';
end;

procedure MakeChild(var C: TChild);
begin
  C := TChild.Create;
end;

procedure OutChild(out C: TChild);
begin
  C := TChild.Create;
end;

procedure SetObject(var O: TObject);
begin
  O := TChild.Create;
end;

procedure OutObject(out O: TObject);
begin
  O := TBase.Create;
end;

procedure SetPointer(var P: Pointer);
begin
  P := Pointer(TChild.Create);
end;

procedure SetClass(var C: TClass);
begin
  C := TChild;
end;

procedure SetInt(var I: Integer);
begin
  I := -7;
end;

procedure OutInt(out I: Integer);
begin
  I := -9;
end;

procedure SetCardinal(var C: Cardinal);
begin
  C := 4000000000;
end;

procedure SetNative(var N: NativeInt);
begin
  N := 99;
end;

procedure SetWord(var W: Word);
begin
  W := 65535;
end;

procedure SetSmall(var S: SmallInt);
begin
  S := -2;
end;

procedure SetByte(var B: Byte);
begin
  B := 200;
end;

procedure SetLoHi(var R: TLoHi);
begin
  R.Lo := 11;
  R.Hi := 22;
end;

procedure THolder.Fill;
begin
  MakeChild(TChild(Obj));
  WriteLn('method object ', Obj.Name);
  Obj.Free;
  SetInt(Integer(Count));
  WriteLn('method integer ', Count);
end;

procedure Locals;
var
  B: TBase;
  P: Pointer;
  CR: TBaseClass;
  C: Cardinal;
  Ch: Char;
  S: ShortInt;
  R: TPair;
begin
  MakeChild(TChild(B));
  WriteLn('var child ', B.Name);
  B.Free;
  OutChild(TChild(B));
  WriteLn('out child ', B.Name);
  B.Free;
  SetObject(TObject(B));
  WriteLn('var object ', B.Name);
  B.Free;
  OutObject(TObject(P));
  WriteLn('out object of pointer ', TBase(P).Name);
  TObject(P).Free;
  SetPointer(Pointer(B));
  WriteLn('var pointer of object ', B.Name);
  B.Free;
  SetClass(TClass(CR));
  WriteLn('var class ', CR.ClassName);
  SetInt(Integer(C));
  WriteLn('var integer ', C);
  OutInt(Integer(C));
  WriteLn('out integer ', C);
  SetWord(Word(Ch));
  WriteLn('var word of char ', Ord(Ch));
  SetByte(Byte(S));
  WriteLn('var byte of shortint ', S);
  SetLoHi(TLoHi(R));
  WriteLn('var record ', R.A, ' ', R.B);
end;

var
  GI: Integer;
  GC: Cardinal;
  GP: Pointer;
  GO: TObject;
  GN: NativeInt;
  GW: Word;
  H: THolder;
begin
  Locals;
  Cardinal(GI) := 4000000000;
  WriteLn('cardinal place ', GI);
  SetCardinal(Cardinal(GI));
  WriteLn('var cardinal ', GI);
  SmallInt(GW) := -1;
  WriteLn('smallint place ', GW);
  SetSmall(SmallInt(GW));
  WriteLn('var smallint of word ', GW);
  SetInt(Integer(GC));
  WriteLn('var integer of cardinal ', GC);
  SetObject(TObject(GN));
  WriteLn('var object of native ', TBase(GN).Name);
  TObject(GN).Free;
  SetNative(NativeInt(GP));
  WriteLn('var native of pointer ', NativeInt(GP));
  SetPointer(Pointer(GO));
  WriteLn('var pointer of object ', GO.ClassName);
  GO.Free;
  TObject(GP) := TChild.Create;
  WriteLn('object place ', TBase(GP).Name);
  TObject(GP).Free;
  Pointer(GO) := Pointer(TBase.Create);
  WriteLn('pointer place ', GO.ClassName);
  GO.Free;
  H := THolder.Create;
  H.Fill;
  H.Free;
  WriteLn('unit ', UnitTypecastArguments);
end.

(* Output:
var child child
out child child
var object child
out object of pointer base
var pointer of object child
var class TChild
var integer 4294967289
out integer 4294967287
var word of char 65535
var byte of shortint -56
var record 11 22
cardinal place -294967296
var cardinal -294967296
smallint place 65535
var smallint of word 65534
var integer of cardinal 4294967289
var object of native child
var native of pointer 99
var pointer of object TChild
object place child
pointer place TBase
method object child
method integer 4294967289
unit TObject 255
*)
