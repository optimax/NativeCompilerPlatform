program HintDirectivesRead;

{$APPTYPE CONSOLE}

// Hint directives and external's arguments, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Hint Directives Read as
// dcc64 Reads Them: a Second deprecated, unsafe, After external, W1010"): a second deprecated among a routine's or a
// method's directives is E1030 'DEPRECATED' at it, a second platform or experimental nothing; unsafe outside types is
// E1030 'UNSAFE' at it wherever it is, in a class or a record nothing; a directive right after external's library or
// name, without the semicolon between, E2070 at it; external's library any expression (external stdcall, E2003). Each
// taken all the same. dcc64's lines. Written for these checks.

type
  TC = class
    procedure M1; deprecated;          deprecated;
    procedure M2; unsafe;          stdcall;
    procedure M3; platform;          platform;
    procedure M4; deprecated;          stdcall;          deprecated;
  end;

  TR = record
    procedure R1; deprecated;          deprecated;
    procedure R2; unsafe;          stdcall;
  end;

  IFoo = interface
    procedure I1; deprecated;          deprecated;
  end;

procedure TC.M1; begin end;
procedure TC.M2; begin end;
procedure TC.M3; begin end;
procedure TC.M4; begin end;
procedure TR.R1; begin end;
procedure TR.R2; begin end;

procedure P1; deprecated; deprecated;
begin end;
procedure P2; deprecated 'x';          deprecated;
begin end;
procedure P3; deprecated;          platform;          deprecated;
begin end;
procedure P4; platform;          platform;
begin end;
procedure P5; experimental;          experimental;
begin end;
procedure P6; deprecated;          stdcall;          deprecated 'y';
begin end;
procedure P7; unsafe;          stdcall;
begin end;
procedure P8; stdcall;          unsafe;
begin end;
procedure P9; unsafe;
begin end;
procedure P10; unsafe;          deprecated;
begin end;
procedure P11; unsafe;          unsafe;
begin end;
procedure P12; deprecated;          unsafe;          overload;
begin end;

procedure E1; external 'a.dll'          stdcall;
procedure E2; external 'a.dll' name 'X'          stdcall;
procedure E6; external          stdcall;
procedure E7; external 'a.dll'          overload;
procedure E8; external 'a.dll'          deprecated;
procedure E9; external 'a.dll' name 'Z'          Foo;
procedure E10; stdcall; external 'a.dll' name 'W'          ;

begin
end.
