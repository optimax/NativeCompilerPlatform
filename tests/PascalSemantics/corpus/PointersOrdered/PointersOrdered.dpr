program PointersOrdered;

{ Pointers ordered (< > <= >=), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Pointers Ordered as dcc64 Refuses
  Them"): ordered by their addresses where either is System's PChar, PWideChar or PAnsiChar (an alias or a distinct copy
  of one too) beside any pointer or nil, and where both move by an integer (a pointer type declared under the switch
  POINTERMATH ON, PByte, any typed pointer where the switch is on); E2015 for other pointers and nil
  (Ptr < Ptr2, PI < PI2, @P <= @Q, PM < PI, Ptr < nil, a pointer to a character type the program declares, constants
  too), for an object beside any of them and for two dynamic arrays; E2008 for an interface, a class reference and a
  dynamic array beside a pointer or nil; a pointer beside an integer E2015 for every comparison (Ptr = I, Ptr < I). }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TFoo = class end;
  TFooClass = class of TFoo;
  IFoo = interface end;
  TRec = record X: Integer; end;
  PRec = ^TRec;
  TArr = array of Integer;
{$POINTERMATH ON}
  PMathInt = ^Integer;
  PMathRec = ^TRec;
  PMathChar = ^Char;
{$POINTERMATH OFF}
  PPlainChar = ^Char;
  PPlainAnsi = ^AnsiChar;
  PCharCopy = type PChar;

function G0: Integer; begin Result := 0; end;

var
  B: Boolean;
  Ptr, Ptr2: Pointer;
  PI, PI2: PInteger;
  PM, PM2: PMathInt;
  PMR: PMathRec;
  PMC: PMathChar;
  PC, PC2: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  PB: PByte;
  PR: PRec;
  PPC: PPlainChar;
  PPA: PPlainAnsi;
  PCC: PCharCopy;
  MS: MarshaledString;
  P, P2: TProc0;
  O, O2: TFoo;
  C: TFooClass;
  I1, I2: IFoo;
  A, A2: TArr;
  I: Integer;
  N: NativeInt;
  X, Y: Integer;
  S: string;
begin
  B := Ptr < Ptr2;
  B := Ptr > Ptr2;
  B := Ptr <= Ptr2;
  B := Ptr >= Ptr2;
  B := PI < PI2;
  B := PR < PR;
  B := PM < PI;
  B := PI < PM;
  B := PM < Ptr;
  B := Ptr < PM;
  B := PM < nil;
  B := nil < PM;
  B := PB < PI;
  B := PB < Ptr;
  B := PI < Ptr;
  B := Ptr < nil;
  B := nil < Ptr;
  B := PI >= nil;
  B := nil < nil;
  B := @P <= @P2;
  B := @X < @Y;
  B := PPC < PPC;
  B := PPA < PPA;
  B := PMC < Ptr;
  B := PMC < nil;
  B := PMC < PPC;
  B := O < O2;
  B := O < nil;
  B := O < Ptr;
  B := Ptr < O;
  B := PC < O;
  B := I1 < I2;
  B := I1 < nil;
  B := nil < I1;
  B := I1 < Ptr;
  B := PI < I1;
  B := PC < I1;
  B := A < A2;
  B := A < nil;
  B := nil < A;
  B := A < Ptr;
  B := PC < A;
  B := C < PI;
  B := PC < C;
  B := Ptr = I;
  B := Ptr = 0;
  B := I = Ptr;
  B := Ptr <> N;
  B := PI = I;
  B := PC = I;
  B := Ptr = G0;
  B := Ptr < I;
  B := PC < I;
  B := Pointer(1) < Pointer(2);
  B := PInteger(1) <= PInteger(2);
  B := nil >= nil;
  { The legal ones. }
  B := PC < PC2;
  B := PC >= PC2;
  B := PA < PA;
  B := PW < PC;
  B := PA < PC;
  B := PI < PC;
  B := PC < PI;
  B := PC < Ptr;
  B := Ptr < PC;
  B := PC < nil;
  B := nil >= PC;
  B := PR < PC;
  B := PPC < PC;
  B := PC < PM;
  B := PC < @P;
  B := PCC < PCC;
  B := MS < MS;
  B := PM < PM2;
  B := PM < PMR;
  B := PM < PB;
  B := PB > PB;
  B := PMC < PMC;
  B := PC < S;
  B := PC < 'abc';
  B := Ptr = Ptr2;
  B := PI <> PI2;
  B := Ptr = nil;
  B := PChar(1) < PChar(2);
  B := PChar(5) < nil;
  B := PByte(3) >= PByte(3);
  B := nil <= PAnsiChar(7);
{$POINTERMATH ON}
  B := PI < PI2;
  B := PR < PR;
  B := PI < PM;
  B := Ptr < PI;
  B := PI < nil;
  B := Ptr < Ptr2;
{$POINTERMATH OFF}
  WriteLn(B);
end.
