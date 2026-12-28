program ParenthesizedCallStatements;

// A call in parentheses as a statement is the call (TO-DO-PAS "Native Pascal: A Parenthesized Call as a Statement"):
// a function's, a method's, a System routine's dcc64 calls, a procedural value's and a property's reader's, each run
// once, its result dropped.

{$APPTYPE CONSOLE}

type
  TFn = function: Integer;
  TFA = function(A: Integer): Integer;
  TR = reference to function: Integer;
  TCounter = class
    FItems: array[0..2] of Integer;
    procedure M;
    function G: Integer;
    function H(A: Integer): Integer;
    function GetP: Integer;
    function GetItem(I: Integer): Integer;
    class function CG: Integer;
    property P: Integer read GetP;
    property Items[I: Integer]: Integer read GetItem;
  end;

var
  Calls: Integer;

procedure TCounter.M; begin Inc(Calls); Writeln('M'); end;
function TCounter.G: Integer; begin Inc(Calls); Writeln('G'); Result := 1; end;
function TCounter.H(A: Integer): Integer; begin Inc(Calls); Writeln('H ', A); Result := A; end;
function TCounter.GetP: Integer; begin Inc(Calls); Writeln('GetP'); Result := 2; end;
function TCounter.GetItem(I: Integer): Integer; begin Inc(Calls); Writeln('GetItem ', I); Result := FItems[I]; end;
class function TCounter.CG: Integer; begin Inc(Calls); Writeln('CG'); Result := 3; end;
function GetValue: Integer; begin Inc(Calls); Writeln('GetValue'); Result := 5; end;
function Twice(A: Integer): Integer; begin Inc(Calls); Writeln('Twice ', A); Result := 2 * A; end;
function GetText: string; begin Inc(Calls); Writeln('GetText'); Result := 'text'; end;

var
  F: TCounter;
  S: string;
  FV: TFn;
  FA: TFA;
  R: TR;
  D: Double;
begin
  F := TCounter.Create;
  S := 'xax';
  D := 2;
  (GetValue);
  (GetValue());
  ((GetValue));
  (Twice(4));
  (GetText);
  (F.M);
  (F.G);
  (F.G());
  (F.H(7));
  (TCounter.CG);
  (F.P);
  F.P;
  (F.Items[1]);
  F.Items[2];
  FV := GetValue;
  (FV());
  FA := Twice;
  (FA(3));
  R := function: Integer begin Inc(Calls); Writeln('R'); Result := 9; end;
  (R());
  (Pos('a', S));
  (Copy(S, 1, 2));
  (Length(S));
  (Sqrt(D));
  (UpCase('a'));
  Writeln('calls ', Calls);
  F.Free;
end.

(* Output:
GetValue
GetValue
GetValue
Twice 4
GetText
M
G
G
H 7
CG
GetP
GetP
GetItem 1
GetItem 2
GetValue
Twice 3
R
calls 17
*)
