program StringBesideRecord;
{ A long string beside a record, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for a String Beside a Record's
  Operator"): a string, an AnsiString or a WideString beside a TGUID, an interface type's GUID or any other record, with
  operators or without, is E2010 naming the string's type first, whatever the operator but in; a short string or a
  character beside one is E2015. After a long string's E2010 beside a value that is no string or character, dcc64 warns
  W1058 where the string is the left operand of + or a comparison, of a UTF-16 string type and no constant (a typed
  constant is none): S = I, S + O, S < G, TS = I; not S - I, KS = I, 'ab' = I, I = S. Written for these checks. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{11111111-2222-3333-4444-555555555555}']
  end;
  TOp = record
    A: Integer;
    class operator Equal(const X, Y: TOp): Boolean;
    class operator Add(const X, Y: TOp): TOp;
  end;
  TPlain = record
    A: Integer;
  end;
  TImp = record
    A: Integer;
    class operator Implicit(const X: TImp): Integer;
  end;
  TStrOp = record
    A: Integer;
    class operator Equal(const X: TStrOp; const Y: string): Boolean;
    class operator Add(const X: TStrOp; const Y: string): TStrOp;
  end;
  TEn = (eA, eB);
  TSet = set of Byte;
  TCls = class of TObject;

class operator TOp.Equal(const X, Y: TOp): Boolean; begin Result := True; end;
class operator TOp.Add(const X, Y: TOp): TOp; begin Result := X; end;
class operator TImp.Implicit(const X: TImp): Integer; begin Result := 0; end;
class operator TStrOp.Equal(const X: TStrOp; const Y: string): Boolean; begin Result := True; end;
class operator TStrOp.Add(const X: TStrOp; const Y: string): TStrOp; begin Result := X; end;

const
  KS = 'abc';
  TS: string = 'abc';

var
  B: Boolean;
  S: string;
  G: TGUID;
  O: TOp;
  P: TPlain;
  M: TImp;
  SO: TStrOp;
  SS: ShortString;
  AS_: AnsiString;
  WS: WideString;
  US: UnicodeString;
  C: Char;
  L: Integer;
  R: Double;
  E: TEn;
  Ptr: Pointer;
  St: TSet;
  Obj: TObject;
  Cls: TCls;

function F: string; begin Result := ''; end;

procedure Records;
begin
  B := S = G;
  B := G = S;
  B := S <> G;
  B := S < G;
  S := S + G;
  B := S = O;
  B := O = S;
  B := S <> O;
  O := S + O;
  O := O + S;
  B := S = P;
  B := P = S;
  B := S = M;
  B := M = S;
  B := SS = G;
  B := AS_ = G;
  B := C = G;
  B := L = G;
  B := G = L;
  B := C = O;
  B := L = O;
  B := 'abc' = G;
  B := G = 'abc';
  B := S - G = S;
  B := S = O.A;
end;

procedure Interfaces;
begin
  B := S = IFoo;
  B := IFoo = S;
  B := SO = S;
  B := S = SO;
  SO := SO + S;
  SO := S + SO;
  B := S <> P;
  B := S >= P;
  B := WS + P = S;
  B := S in P;
end;

procedure OtherValues;
begin
  B := S - L = S;
  B := S * L = S;
  B := S = R;
  B := S = B;
  B := S = E;
  B := S = Ptr;
  B := S = St;
  B := S = Obj;
  B := S > L;
  B := S <= G;
  B := S in St;
  B := S = Cls;
  B := S < Cls;
end;

procedure Constants;
begin
  B := KS = L;
  B := TS = L;
  B := F = L;
  B := (S) = L;
  B := S + 'a' = L;
  B := WS = L;
  B := US = L;
  B := 'ab' = L;
  B := KS + S = L;
  B := WS = P;
  B := 'a' = P;
end;

procedure Joined;
begin
  S := S + L;
  S := S + R;
  S := S + Obj;
  S := S + P;
  S := P + S;
  S := L + S;
end;

begin
end.
