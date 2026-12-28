program FirstOverloadAfterNoOverload;

{ A call that no overload takes, its arguments checked again against the first overload, as dcc64 37.0 checks them
  after its E2250 (TO-DO-PAS "Native Pascal: A Call Checked Again Against the First Overload After E2250, as dcc64", its
  probes): at the closing parenthesis, through the flood control, so that only the first warning shows (W1058, W1057,
  W1012) and the first error after it; after E2034 and beside an argument in error too. UpCase of a value that is no
  character is E2250. }

{$APPTYPE CONSOLE}

type
  TC = class
    procedure M(A: Integer; B: Integer); overload;
    procedure M(X: Double); overload;
  end;

procedure TC.M(A: Integer; B: Integer); begin end;
procedure TC.M(X: Double); begin end;

procedure F(const A: ShortString; I: Integer); overload; begin end;
procedure F(X: Double); overload; begin end;
procedure P(S: string; I: Integer); overload; begin end;
procedure P(D: Double); overload; begin end;
procedure B(X: Byte; I: Integer); overload; begin end;
procedure B(S: string); overload; begin end;
procedure T(const A, C: ShortString; I: Integer); overload; begin end;
procedure T(X: Double); overload; begin end;
procedure V(A: AnsiString; I: Integer); overload; begin end;
procedure V(X: Double); overload; begin end;

var
  I: Integer; S: string; SS: ShortString; D: Double; C: Char; A: AnsiString; Flag: Boolean; O: TC;

begin
  F(S, 'a');
  F('a',                   'b');
  F(S);
  F(Flag,                   Flag);
  F(S,                   I, I);
  P(SS,                   'a');
  B(300,                   'a');
  T(S, 1.5,                   'a');
  V(S,                   'a');
  T(S,
    S,
    'a');
  T(S, Missing);
  O.M(S,                   S);
  I := 'x';
  C := UpCase(S);
  C := UpCase(SS);
  C := UpCase(I);
  C := UpCase(D);
  C := UpCase('ab');
  C := UpCase(C);
end.
