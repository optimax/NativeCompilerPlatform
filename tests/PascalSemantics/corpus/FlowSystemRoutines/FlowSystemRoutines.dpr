program FlowSystemRoutines;

{ System's routines that give a variable a value (Read, ReadLn, Val, New, GetMem: H2077
  of the value before; none of W1036 after) and those that take it by reference (followed no further).
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

var
  F: TextFile;
  G: File;

procedure PRead;
var I: Integer;
begin
  I := 1;
  Read(F, I);
  WriteLn(I);
end;

procedure PReadUnused;
var I: Integer;
begin
  Read(F, I);
end;

procedure PVal;
var I, C: Integer;
begin
  I := 1; C := 2;
  Val('5', I, C);
  WriteLn(I, C);
end;

procedure PValUnused;
var I, C: Integer;
begin
  Val('5', I, C);
end;

procedure PNew;
var P: PInteger;
begin
  P := nil;
  New(P);
  WriteLn(P^);
end;

procedure PNewUnused;
var P: PInteger;
begin
  New(P);
end;

procedure PGetMem;
var P: Pointer;
begin
  P := nil;
  GetMem(P, 4);
  WriteLn(NativeInt(P));
end;

procedure PReallocMem;
var P: Pointer;
begin
  P := nil;
  ReallocMem(P, 4);
  WriteLn(NativeInt(P));
end;

procedure PFillChar;
var I: Integer;
begin
  I := 1;
  FillChar(I, SizeOf(I), 0);
  WriteLn(I);
end;

procedure PMove;
var I, J: Integer;
begin
  I := 1; J := 2;
  Move(I, J, SizeOf(I));
  WriteLn(J);
end;

procedure PBlockRead;
var B: Byte; N: Integer;
begin
  B := 1; N := 2;
  BlockRead(G, B, 1, N);
  WriteLn(B, N);
end;

procedure PAtomic;
var I: Integer;
begin
  I := 1;
  AtomicIncrement(I);
  WriteLn(I);
end;

procedure PAtomicX;
var I: Integer;
begin
  I := 1;
  AtomicExchange(I, 5);
  WriteLn(I);
end;

procedure PReadUninit;
var I: Integer;
begin
  Read(F, I);
  WriteLn(I);
end;

procedure PValUninit;
var I, C: Integer;
begin
  Val('5', I, C);
  WriteLn(I, C);
end;

procedure PNewUninit;
var P: PInteger;
begin
  New(P);
  WriteLn(P^);
end;

procedure PDispose;
var P: PInteger;
begin
  New(P);
  Dispose(P);
end;

procedure PFreeMem;
var P: Pointer;
begin
  GetMem(P, 4);
  FreeMem(P);
end;

procedure PFreeMemUninit;
var P: Pointer;
begin
  FreeMem(P);
end;

procedure PFillUninit;
var I: Integer;
begin
  FillChar(I, SizeOf(I), 0);
  WriteLn(I);
end;

procedure PStrNum;
var I: Integer; S: string;
begin
  Str(I, S);
  WriteLn(S);
end;

procedure PReadLn2;
var I, J: Integer;
begin
  I := 1;
  ReadLn(F, I, J);
  WriteLn(J);
end;

procedure PValCodeOnly;
var I, C: Integer;
begin
  C := 5;
  Val('5', I, C);
  WriteLn(I);
end;

procedure PDisposeUninit;
var P: PInteger;
begin
  Dispose(P);
end;

procedure PBlockReadUninit;
var B: Byte; N: Integer;
begin
  BlockRead(G, B, 1, N);
  WriteLn(B, N);
end;

procedure PAtomicUninit;
var I: Integer;
begin
  AtomicIncrement(I);
  WriteLn(I);
end;

begin
end.
