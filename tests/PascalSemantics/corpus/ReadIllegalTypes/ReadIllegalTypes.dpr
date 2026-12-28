program ReadIllegalTypes;

{ Read and ReadLn of a variable of each kind, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: E2055 for Read and
  ReadLn of a Pointer or a Record, as dcc64", its probes): of an integer, a real, a character or a string type, or an
  array of characters from 0, taken; of a pointer, PChar and PWideChar too, a record, an object, a class, an interface,
  a class reference, another array, a set, an enumeration, a Boolean, a ByteBool, a Variant and an OleVariant E2055
  "Illegal type in Read/Readln statement", after a text file and among other arguments too, the second of two on a line
  left out by dcc64's rule for errors close together; a procedural variable, plain or a method pointer, E2064. Written
  for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record A: Integer; end;
  TE = (EA, EB);
  TP = procedure;
  TM = procedure of object;
  TOb = object X: Integer; end;

var
  I: Integer; P: Pointer; R: TR; PI: PInteger; O: TObject; A: array[0..2] of Integer; D: array of Integer;
  T: set of Byte; E: TE; B: Boolean; V: Variant; PC: PChar; PR: TP; CA: array[0..9] of Char; SS: ShortString;
  WS: WideString; X: Double; C: Char; AC: AnsiChar; I64: Int64; CU: Currency; IU: IInterface; CL: TClass; M: TM;
  F: Text; EX: Extended; AST: AnsiString; BB: ByteBool; PWC: PWideChar; OV: OleVariant; CA1: array[1..9] of Char;
  S: string; TS: TOb;

procedure R1;
begin
  ReadLn(P);
end;

procedure R2;
begin
  Read(R);
end;

procedure R3;
begin
  ReadLn(PI);
end;

procedure R4;
begin
  ReadLn(O);
end;

procedure R5;
begin
  ReadLn(A);
end;

procedure R6;
begin
  ReadLn(D);
end;

procedure R7;
begin
  ReadLn(T);
end;

procedure R8;
begin
  ReadLn(E);
end;

procedure R9;
begin
  ReadLn(B);
end;

procedure R10;
begin
  ReadLn(V);
end;

procedure R11;
begin
  ReadLn(PC);
end;

procedure R12;
begin
  ReadLn(PR);
end;

procedure R13;
begin
  ReadLn(CA);
end;

procedure R14;
begin
  ReadLn(SS);
end;

procedure R15;
begin
  ReadLn(WS);
end;

procedure R16;
begin
  ReadLn(X);
end;

procedure R17;
begin
  ReadLn(C);
end;

procedure R18;
begin
  ReadLn(AC);
end;

procedure R19;
begin
  ReadLn(I64);
end;

procedure R20;
begin
  ReadLn(CU);
end;

procedure R21;
begin
  ReadLn(IU);
end;

procedure R22;
begin
  ReadLn(CL);
end;

procedure R23;
begin
  ReadLn(M);
end;

procedure R24;
begin
  ReadLn(F, P);
end;

procedure R25;
begin
  ReadLn(I, P);
end;

procedure R26;
begin
  ReadLn(P, I);
end;

procedure R27;
begin
  ReadLn(P, R);
end;

procedure R28;
begin
  Read(P);
end;

procedure R29;
begin
  ReadLn(EX);
end;

procedure R30;
begin
  ReadLn(AST);
end;

procedure R31;
begin
  ReadLn(BB);
end;

procedure R32;
begin
  ReadLn(PWC);
end;

procedure R33;
begin
  ReadLn(OV);
end;

procedure R34;
begin
  ReadLn(CA1);
end;

procedure R35;
begin
  ReadLn(S);
end;

procedure R36;
begin
  ReadLn(TS);
end;

begin
  I := 0;
end.
