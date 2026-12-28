program RealConstantSelfOverloads;
{ A real constant and a generic class's Self among overloads, as dcc64 37.0 chooses (TO-DO-PAS "Native Pascal: A Real
  Constant and a Generic Class's Self Among Overloads, as dcc64", its probes). A real constant is an Extended: of
  overloads of Single, Double, Currency and Extended it takes the Extended's, so TStringBuilder's Append and Insert, which
  have one, take a constant (Append(0.12345678) writes 0.12345678, not a Currency's 0.1235). In a generic class's method,
  Self, a variable and a field of the class's own type cost as an object does: of overloads of a string and a TObject the
  TObject's, of TObject and its ancestor the ancestor's, of Integer and TObject, of TObject and another instance of the
  class (TBox<Integer>), of TObject and Variant the TObject's, of Pointer and Variant the Pointer's; of TObject and the
  class itself the class's, of TObject and a generic ancestor made of the type parameter (TBase<T>) TObject's, of a string
  and that ancestor the ancestor's. A field of another generic instance made of T (TList<T>) takes TObject's. dcc64's
  output. }
uses
  System.SysUtils, System.Generics.Collections;

type
  TRoot = class
  end;
  TBase<T> = class(TRoot)
  end;
  TBox<T> = class(TBase<T>)
    FOther: TBox<T>;
    FList: TList<T>;
    function M(O: TObject): string; overload;
    function M(B: TBox<T>): string; overload;
    function N(O: TObject): string; overload;
    function N(B: TBase<T>): string; overload;
    function P(const S: string): string; overload;
    function P(B: TBase<T>): string; overload;
    procedure Go;
  end;

procedure R(const V: Single); overload; begin WriteLn('R Single'); end;
procedure R(const V: Double); overload; begin WriteLn('R Double'); end;
procedure R(const V: Currency); overload; begin WriteLn('R Currency'); end;
procedure R(const V: Extended); overload; begin WriteLn('R Extended'); end;

procedure L(V: Single); overload; begin WriteLn('L Single'); end;
procedure L(V: Double); overload; begin WriteLn('L Double'); end;

function F(I: Integer; const S: string): string; overload; begin Result := 'F string ' + S; end;
function F(I: Integer; O: TObject): string; overload; begin Result := 'F TObject ' + O.ClassName; end;

function G(O: TObject): string; overload; begin Result := 'G TObject'; end;
function G(O: TRoot): string; overload; begin Result := 'G TRoot'; end;

function H(I: Integer): string; overload; begin Result := 'H Integer'; end;
function H(O: TObject): string; overload; begin Result := 'H TObject'; end;

function J(O: TObject): string; overload; begin Result := 'J TObject'; end;
function J(O: TBox<Integer>): string; overload; begin Result := 'J TBox<Integer>'; end;

function K(O: TObject): string; overload; begin Result := 'K TObject'; end;
function K(V: Variant): string; overload; begin Result := 'K Variant'; end;

function Q(P: Pointer): string; overload; begin Result := 'Q Pointer'; end;
function Q(V: Variant): string; overload; begin Result := 'Q Variant'; end;

function TBox<T>.M(O: TObject): string; begin Result := 'M TObject'; end;
function TBox<T>.M(B: TBox<T>): string; begin Result := 'M TBox<T>'; end;
function TBox<T>.N(O: TObject): string; begin Result := 'N TObject'; end;
function TBox<T>.N(B: TBase<T>): string; begin Result := 'N TBase<T>'; end;
function TBox<T>.P(const S: string): string; begin Result := 'P string'; end;
function TBox<T>.P(B: TBase<T>): string; begin Result := 'P TBase<T>'; end;

procedure TBox<T>.Go;
var
  B: TBox<T>;
begin
  B := Self;
  FOther := Self;
  WriteLn(F(1, Self));
  WriteLn(F(2, B));
  WriteLn(F(3, FOther));
  WriteLn(G(Self));
  WriteLn(H(Self));
  WriteLn(J(Self));
  WriteLn(K(Self));
  WriteLn(Q(Self));
  WriteLn(M(Self));
  WriteLn(N(Self));
  WriteLn(P(Self));
  WriteLn(F(4, FList));
end;

var
  SB: TStringBuilder;
  Box: TBox<Integer>;
begin
  SB := TStringBuilder.Create;
  SB.Append(0.12345678).Append('|').Append(1.5).Append('|').Append(1E300).Append('|').Append(-2.5E-10);
  SB.Insert(0, '|').Insert(0, 0.98765432).Insert(0, '|').Insert(0, 7.0);
  WriteLn(SB.ToString);
  SB.Free;
  R(0.1);
  L(0.1);
  Box := TBox<Integer>.Create;
  Box.FList := TList<Integer>.Create;
  Box.Go;
  Box.FList.Free;
  Box.Free;
end.
(* Output:
7|0.98765432|0.12345678|1.5|1E300|-2.5E-10
R Extended
L Double
F TObject TBox<System.Integer>
F TObject TBox<System.Integer>
F TObject TBox<System.Integer>
G TRoot
H TObject
J TObject
K TObject
Q Pointer
M TBox<T>
N TObject
P TBase<T>
F TObject TList<System.Integer>
*)
