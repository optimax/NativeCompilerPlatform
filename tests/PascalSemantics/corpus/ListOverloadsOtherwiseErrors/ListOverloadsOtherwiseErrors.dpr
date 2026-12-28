program ListOverloadsOtherwiseErrors;

{$APPTYPE CONSOLE}

// Bracketed lists given to sets, and 0 given to pointers, as dcc64 37.0 reports them: an integer of 8 bytes is no ordinal
// in a set's list (E2001, after another element E2010 'Integer' and 'Int64'), a Variant neither; among overloads a set of
// integers is chosen for them where the arrays beside it lose their values, and for a constant beyond 0 to 255 where they
// do not take it, its errors then reported, a constant beyond W1012 and E1012, after an element's own error too; 0 is nil
// to a pointer type, W1013, not a constant named alone, nor to a class, nor beside =.

type
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;
  TPtrs = array of Pointer;

procedure TakeSet(const S: TByteSet); begin end;
procedure T1(const S: TByteSet); overload; begin Writeln('T1 set'); end;
procedure T1(const A: array of Byte); overload; begin Writeln('T1 open'); end;
procedure T2(const S: TByteSet); overload; begin Writeln('T2 set'); end;
procedure T2(const A: array of Integer); overload; begin Writeln('T2 open'); end;
procedure T3(const S: TCharSet); overload; begin Writeln('T3 set'); end;
procedure T3(const A: array of AnsiChar); overload; begin Writeln('T3 open'); end;
procedure T4(const S: TByteSet); overload; begin Writeln('T4 set'); end;
procedure T4(const A: array of Int64); overload; begin Writeln('T4 open'); end;
procedure TakeP(P: Pointer); begin end;
procedure TakeO(O: TObject); begin end;
procedure TakeK(const A: array of Pointer); begin end;

const
  K = 0;
  CA: array[0..0] of Pointer = (0);

var
  L: Int64;
  V: Variant;
  N: NativeInt;
  U: UInt64;
  B: Byte;
  S: TByteSet;
  P: Pointer;
  O: TObject;
  D: TPtrs;
  PC: PChar;

begin
  L := 1; V := 1; N := 1; U := 1; B := 1;
  TakeSet([300]);
  TakeSet([1..300]);
  TakeSet([0..256]);
  TakeSet([L]);
  TakeSet([N]);
  TakeSet([1, L]);
  TakeSet([V]);
  TakeSet([B, 5000000000]);
  TakeSet([U]);
  TakeSet([-1]);
  S := [L];
  S := [U];
  S := [Int64(5)];
  S := [5000000000];
  T1([B, L]);
  T1([V, 1]);
  T1([L,                   300]);
  T2([N]);
  T2([L]);
  T2([V]);
  T3([V]);
  T1([-1]);
  T4([U]);
  P := 0;
  O := 0;
  TakeP(0);
  TakeO(0);
  D := [0];
  D := [1];
  PC := 0;
  if P = 0 then;
  P := (0);
  P := -0;
  P := 0 * 5;
  P := Ord(False);
  TakeK([K]);
  TakeK([(0)]);
  D := [K];
  P := Pointer(K);
end.
