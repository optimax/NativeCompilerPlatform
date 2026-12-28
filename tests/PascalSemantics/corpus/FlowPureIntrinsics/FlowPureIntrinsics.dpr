program FlowPureIntrinsics;

{ Which of System's routines call nothing to the data flow (Abs, Odd, Round, Trunc...)
  and which call (Int, Frac, Sqrt, Sin, Exp, UpCase); set membership calls nothing.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TCharSet = set of Char;
  TLetterSet = set of 'a'..'z';
  TAnsiSet = set of AnsiChar;

var
  S: TCharSet;
  L: TLetterSet;
  AnsiS: TAnsiSet;

procedure R1; var C: Char; B: Boolean;
begin C := 'c'; B := C in S; end;

procedure R2; var C: Char; B: Boolean;
begin C := 'c'; B := C in AnsiS; end;

procedure R3; var C: Char; B: Boolean;
begin C := 'c'; B := C in L; end;

procedure R4; var C: Char; B: Boolean;
begin C := 'c'; B := C in [C]; end;

procedure R5; var C: Char; B: Boolean;
begin C := 'c'; B := C in [C, 'a']; end;

procedure R6; var C: Char; B: Boolean;
begin C := 'c'; B := C in [C] + ['z']; end;

procedure R7; var C: Char; B: Boolean;
begin C := 'c'; B := not (C in S); end;

procedure R8; var C: Char; B: Boolean;
begin C := 'c'; B := C in S + ['x']; end;

procedure R9; var X, Y: Double;
begin X := 1.5; Y := Sqrt(X); end;

procedure R10; var X, Y: Double;
begin X := 1.5; Y := Frac(X); end;

procedure R11; var X, Y: Double;
begin X := 1.5; Y := Sin(X); end;

procedure R12; var P: Pointer; B: Boolean;
begin P := nil; B := Assigned(P); end;

procedure R13; var I, J: Integer;
begin I := 1; J := Pred(I); end;

procedure R14; var I, J: Word;
begin I := 1; J := Swap(I); end;

procedure R15; var X: Double; I: Int64;
begin X := 1.5; I := Trunc(X); end;

procedure R16; var I, J: Integer;
begin I := 1; J := High(I); end;

procedure R17; var I: Integer; P: Pointer;
begin I := 1; P := Ptr(I); end;

procedure R18; var X, Y: Double;
begin X := 1.5; Y := Abs(X); end;

procedure R19; var X, Y: Double;
begin X := 1.5; Y := Exp(X); end;

procedure R20; var I: Integer; B: Boolean;
begin I := 1; B := Odd(I) or (I > 2); end;

procedure R21; var C: Char; D: Char;
begin C := 'a'; D := UpCase(C); end;

procedure R22; var I, J: Int64;
begin I := 1; J := I div 7; end;

procedure R23; var I: Integer; X: Double;
begin I := 1; X := I / 2; end;

procedure R24; var X, Y: Single;
begin X := 1.5; Y := X * X; end;

procedure R25; var X: Currency; Y: Currency;
begin X := 1.5; Y := X * 2; end;

procedure R26; var X: Double; I: Integer;
begin X := 1.5; I := Round(X) + Trunc(X); end;

begin
end.
