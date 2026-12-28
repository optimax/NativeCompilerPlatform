program FlowPureExpressions;

{ A value read only by an assignment whose value nothing reads, where its expression
  calls nothing (System's routines compiled in place among them), is hinted too; a global declared with a
  value is never H2164.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TE = (e1, e2, e3);
  TSE = set of TE;
  TCS = set of AnsiChar;

var
  F: TextFile;
  Unused1: Integer = 5;
  Unused2: string = 'x';
  Unused3: Integer;

procedure P1; var C: AnsiChar; B: Boolean; S: TCS;
begin S := []; C := 'c'; B := C in S; end;

procedure P2; var C: AnsiChar; B: Boolean;
begin C := 'c'; B := C in ['a', 'b']; end;

procedure P3; var C: AnsiChar; B: Boolean;
begin C := 'c'; B := C in [C]; end;

procedure P4; var C: AnsiChar; B: Boolean; S: TCS;
begin S := []; C := 'c'; B := not (C in S); end;

procedure P5; var C: AnsiChar; B: Boolean; S: TCS;
begin S := []; C := 'c'; B := C in S + ['x']; end;

procedure P6; var E: TE; B: Boolean;
begin E := e1; B := E in [E]; end;

procedure P7; var E: TE; B: Boolean; SE: TSE;
begin SE := []; E := e1; B := E in SE + [e2]; end;

procedure P8; var I: Integer; B: Boolean;
begin I := 1; B := I in [I, 2]; end;

procedure P9; var X, Y: Double;
begin X := 1.0; Y := X * 2; end;

procedure P10; var I: Integer; D: Double;
begin I := 1; D := I; end;

procedure P11; var I, J: Integer;
begin I := 1; J := Abs(I); end;

procedure P12; var I, J: Integer;
begin I := 1; J := Ord(Odd(I)); end;

procedure P13; var I, J: Integer;
begin I := 1; J := Succ(I); end;

procedure P14; var C: Char; J: Integer;
begin C := 'a'; J := Ord(C); end;

procedure P15; var I: Integer; C: Char;
begin I := 65; C := Chr(I); end;

procedure P16; var I, J: Integer;
begin I := 1; J := I div 3; end;

procedure P17; var X: Double; I: Integer;
begin X := 1.5; I := Trunc(X); end;

procedure P18; var X: Double; I: Integer;
begin X := 1.5; I := Round(X); end;

procedure P19; var X, Y: Double;
begin X := 1.5; Y := Sqr(X); end;

procedure P20; var I, J: Integer;
begin I := 1; J := Hi(I) + Lo(I); end;

procedure P21; var I: Integer; J: Int64;
begin I := 1; J := I * Int64(2); end;

procedure P22; var I, J: Integer;
begin I := 1; J := I mod 3; end;

procedure P23; var I, J: Integer;
begin I := 1; J := I shl 3; end;

procedure P24; var X, Y: Double;
begin X := 1.5; Y := X / 3; end;

procedure P25; var X, Y: Extended;
begin X := 1.5; Y := Int(X); end;

procedure P26; var I, J: Integer;
begin
  ReadLn(F, I, J);
end;

procedure P27; var I: Integer;
begin
  Read(F,
    I);
end;

procedure P28; var C: Char; B: Boolean;
begin C := 'c'; B := C in ['a', 'b']; end;

procedure P29; var I: Integer; J: Byte;
begin I := 1; J := I; end;

procedure P30; var B, B2: Boolean; I: Integer;
begin I := 1; B := I > 0; B2 := B and True; end;

begin
end.
