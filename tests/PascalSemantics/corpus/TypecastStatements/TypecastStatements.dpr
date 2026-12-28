program TypecastStatements;

{ A typecast to a type that is no procedural type as a statement is E2014, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: E2014 for a Typecast as a Statement"), naming the type cast to, on dcc64's lines: of a variable of each kind, an
  untyped pointer's target, a constant, an operator's, a field's, an element's and a pointer's target's value, a variant,
  an intrinsic dcc64 makes inline (Abs, Length, Trunc, Round), and a call cast to another type than its result's (a
  distinct type's, an ancestor's, a descendant's, a Pointer, a narrower or wider integer, ByteBool), parenthesized too. A
  typecast of a call to its result's own type (an alias's too) is the call: a function's, by its name too, a method's, a
  class function's, a property's getter's, an indexed and a default property's, a procedural value's (a function's
  without parentheses too), a System routine's that dcc64 calls (Pos, Random, Copy, ParamCount, ParamStr), through such
  typecasts and parentheses; and so is one a record's class operator converts. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;
  TOpRec = record
    A: Integer;
    class operator Explicit(V: Integer): TOpRec;
    class operator Implicit(V: TOpRec): Integer;
  end;
  TFoo = class
  private
    FV: Integer;
    function GetV: Integer;
    function GetItem(I: Integer): Integer;
  public
    function M: Integer;
    class function CM: Integer;
    procedure Go;
    property PV: Integer read GetV;
    property FVP: Integer read FV;
    property Items[I: Integer]: Integer read GetItem; default;
  end;
  TFooClass = class of TFoo;
  TMyInt = Integer;
  TDist = type Integer;
  TArr = array[0..1] of Integer;
  TDyn = array of Integer;
  TSet = set of 0..7;
  TColor = (Red, Green);
  TFunc0 = function: Integer;
  TRefI = reference to function: Integer;
  TNotify = procedure of object;

class operator TOpRec.Explicit(V: Integer): TOpRec; begin Result.A := V; end;
class operator TOpRec.Implicit(V: TOpRec): Integer; begin Result := V.A; end;
function TFoo.GetV: Integer; begin Result := 1; end;
function TFoo.GetItem(I: Integer): Integer; begin Result := I; end;
function TFoo.M: Integer; begin Result := 1; end;
class function TFoo.CM: Integer; begin Result := 1; end;
procedure TFoo.Go; begin end;

function GetValue: Integer; begin Result := 1; end;
function GetCardinal: Cardinal; begin Result := 1; end;
function GetObj: TObject; begin Result := nil; end;
function GetFoo: TFoo; begin Result := nil; end;
function GetRec: TRec; begin Result.A := 1; end;
function GetOp: TOpRec; begin Result.A := 1; end;
function GetPtr: Pointer; begin Result := nil; end;
function GetDyn: TDyn; begin Result := nil; end;
function GetStr: string; begin Result := ''; end;
function GetIntf: IInterface; begin Result := nil; end;
function GetColor: TColor; begin Result := Red; end;
function GetDist: TDist; begin Result := 1; end;
function GetClass: TFooClass; begin Result := TFoo; end;
function GetBool: Boolean; begin Result := True; end;
function GetChar: Char; begin Result := 'a'; end;
function GetI64: Int64; begin Result := 1; end;

var
  I: Integer;
  O: TObject;
  F: TFoo;
  Rec: TRec;
  Op: TOpRec;
  S: string;
  AS1: AnsiString;
  SS: ShortString;
  D: Double;
  C: TFooClass;
  Intf: IInterface;
  Arr: TArr;
  Dyn: TDyn;
  St: TSet;
  Co: TColor;
  B: Boolean;
  V: Variant;
  Ptr: Pointer;
  F0: TFunc0;
  RI: TRefI;
  N: TNotify;
  Ch: Char;
  I64: Int64;

begin
  TObject(O);
  Integer(I);
  TRec(Rec);
  Pointer(O);
  Byte(I);
  string(S);
  AnsiString(S);
  ShortString(SS);
  Double(D);
  TFooClass(C);
  IInterface(Intf);
  TArr(Arr);
  TSet(St);
  TColor(Co);
  Boolean(B);
  Variant(I);
  Integer(Ptr^);
  TRec(Ptr^);
  TObject(Ptr^);
  (TObject(O));
  Integer(5);
  TColor(1);
  TMethod(N);
  Pointer(Dyn);
  Integer(Ch);
  Int64(I64);
  Pointer(F);
  TFoo(O);
  Cardinal(I);
  Integer(Rec);
  Integer(GetValue + 1);
  Integer(I + GetValue);
  Integer(-GetValue);
  Boolean(GetValue = 1);
  Integer(Abs(I));
  Integer(Length(S));
  Integer(Trunc(D));
  Int64(Round(D));
  Integer(PInteger(GetPtr)^);
  Integer(GetDyn[0]);
  Integer(GetRec.A);
  Integer(F.FVP);
  Integer(V);
  string(AS1);
  Byte(GetValue);
  Pointer(GetObj);
  TObject(TFoo.Create);
  Cardinal(GetValue);
  Integer(GetCardinal);
  TFoo(GetObj);
  TObject(GetFoo);
  TDist(GetValue);
  Integer(GetDist);
  Byte(GetColor);
  ByteBool(GetBool);
  Word(GetChar);
  Int64(GetValue);
  Integer(GetI64);
  string(GetStr + 'a');
  Integer((GetValue) + 0);
  Integer(GetValue);
  Integer(GetValue());
  TObject(GetObj);
  TRec(GetRec());
  string(GetStr);
  IInterface(GetIntf);
  TColor(GetColor);
  TMyInt(GetValue);
  Boolean(GetBool);
  Char(GetChar);
  Int64(GetI64);
  TFooClass(GetClass);
  Integer((GetValue));
  (Integer(GetValue));
  Integer(Integer(GetValue));
  Integer(F.M);
  Integer(TFoo(O).M);
  Integer(TFoo.CM);
  Integer(F.PV);
  Integer(F.Items[0]);
  Integer(F[0]);
  Integer(F0);
  Integer(F0());
  Integer(RI);
  Integer(RI());
  Integer(Pos('a', S));
  Integer(Random(5));
  string(Copy(S, 1, 1));
  Integer(ParamCount);
  string(ParamStr(0));
  TOpRec(5);
  TOpRec(I);
  Integer(Op);
  Integer(GetOp);
  TFoo(O).Go;
end.
