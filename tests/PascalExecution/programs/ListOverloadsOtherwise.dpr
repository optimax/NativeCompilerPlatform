program ListOverloadsOtherwise;
{ Bracketed lists and 0 among overloads, as dcc64 37.0 chooses (TO-DO-PAS "Native Pascal: Bracketed Lists Among Overloads of
  Sets and Arrays Where dcc64 Ranks Them Otherwise", its probes): an Int64, a UInt64 or a Variant given to a set of Byte
  beside arrays, which take it where they do not lose its values or keep it a Variant, a dynamic array's before the set's
  where they do; [300] a dynamic array of Byte's before a set's; 0 nil of a pointer type, W1013, after a Variant's and a
  real's, a typed pointer's before an untyped one's, alone and in a list at its level among open and dynamic arrays; a list
  of nil, untyped pointers and objects to two open arrays of classes the descendant's; a procedure's name an open array
  of its procedural type's before a dynamic array's; an empty list among open arrays of text types, each pair as dcc64
  takes it. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TByteSet = set of Byte;
  TInts = array of Integer;
  TBytes = array of Byte;
  TInt64s = array of Int64;
  TVars = array of Variant;
  TPChars = array of PChar;
  TPtrs = array of Pointer;
  PInt = ^Integer;
  TBase = class end;
  TDerived = class(TBase) end;
  TProc = procedure;
  TProcs = array of TProc;

procedure S0(const S: TByteSet); overload; begin Writeln('S0 set'); end;
procedure S0(const A: TInts); overload; begin Writeln('S0 TInts'); end;
procedure S1(const S: TByteSet); overload; begin Writeln('S1 set'); end;
procedure S1(const A: TBytes); overload; begin Writeln('S1 TBytes'); end;
procedure S2(const S: TByteSet); overload; begin Writeln('S2 set'); end;
procedure S2(const A: array of const); overload; begin Writeln('S2 const'); end;
procedure S3(const S: TByteSet); overload; begin Writeln('S3 set'); end;
procedure S3(const A: TInt64s); overload; begin Writeln('S3 TInt64s'); end;
procedure S4(const S: TByteSet); overload; begin Writeln('S4 set'); end;
procedure S4(const A: array of Int64); overload; begin Writeln('S4 open Int64'); end;
procedure S5(const S: TByteSet); overload; begin Writeln('S5 set'); end;
procedure S5(const A: TVars); overload; begin Writeln('S5 TVars'); end;
procedure S6(const S: TByteSet); overload; begin Writeln('S6 set'); end;
procedure S6(const A: array of Variant); overload; begin Writeln('S6 open Variant'); end;

procedure ZA(P: Pointer); overload; begin Writeln('ZA Pointer'); end;
procedure ZA(P: PChar); overload; begin Writeln('ZA PChar'); end;
procedure ZB(P: PInt); overload; begin Writeln('ZB PInt'); end;
procedure ZB(P: Pointer); overload; begin Writeln('ZB Pointer'); end;
procedure ZC(P: Pointer); overload; begin Writeln('ZC Pointer'); end;
procedure ZC(V: Variant); overload; begin Writeln('ZC Variant'); end;
procedure ZD(P: Pointer); overload; begin Writeln('ZD Pointer'); end;
procedure ZD(X: Double); overload; begin Writeln('ZD Double'); end;
procedure ZE(P: TProc); overload; begin Writeln('ZE TProc'); end;
procedure ZE(P: Pointer); overload; begin Writeln('ZE Pointer'); end;

procedure LA(const A: array of PChar); overload; begin Writeln('LA open PChar'); end;
procedure LA(const A: array of Pointer); overload; begin Writeln('LA open Pointer'); end;
procedure LC(const A: array of PChar); overload; begin Writeln('LC open PChar'); end;
procedure LC(const A: TPtrs); overload; begin Writeln('LC TPtrs'); end;
procedure LD(const A: TPChars); overload; begin Writeln('LD TPChars'); end;
procedure LD(const A: array of Pointer); overload; begin Writeln('LD open Pointer'); end;
procedure LE(const A: array of PChar); overload; begin Writeln('LE open PChar'); end;
procedure LE(const A: TPChars); overload; begin Writeln('LE TPChars'); end;
procedure LG(const A: array of Pointer); overload; begin Writeln('LG open Pointer'); end;
procedure LG(const A: array of TObject); overload; begin Writeln('LG open TObject'); end;
procedure LH(const A: array of PInt); overload; begin Writeln('LH open PInt'); end;
procedure LH(const A: array of Pointer); overload; begin Writeln('LH open Pointer'); end;
procedure LI(const A: array of PChar); overload; begin Writeln('LI open PChar'); end;
procedure LI(const A: TInts); overload; begin Writeln('LI TInts'); end;
procedure LJ(const A: TPChars); overload; begin Writeln('LJ TPChars'); end;
procedure LJ(const A: array of Integer); overload; begin Writeln('LJ open Integer'); end;
procedure LK(const A: array of Pointer); begin Writeln('LK ', Length(A), ' ', A[0] = nil); end;

procedure NA(const A: array of TDerived); overload; begin Writeln('NA open TDerived'); end;
procedure NA(const A: array of TBase); overload; begin Writeln('NA open TBase'); end;
procedure NB(const A: array of TBase); overload; begin Writeln('NB open TBase'); end;
procedure NB(const A: array of TDerived); overload; begin Writeln('NB open TDerived'); end;
procedure ND(const A: array of TObject); overload; begin Writeln('ND open TObject'); end;
procedure ND(const A: array of TBase); overload; begin Writeln('ND open TBase'); end;

procedure P0; begin end;
procedure PA(const A: array of TProc); overload; begin Writeln('PA open TProc'); end;
procedure PA(const A: TProcs); overload; begin Writeln('PA TProcs'); end;

procedure E1(const A: array of string); overload; begin Writeln('E1 string'); end;
procedure E1(const A: array of AnsiString); overload; begin Writeln('E1 AnsiString'); end;
procedure E2(const A: array of string); overload; begin Writeln('E2 string'); end;
procedure E2(const A: array of AnsiChar); overload; begin Writeln('E2 AnsiChar'); end;
procedure E3(const A: array of AnsiString); overload; begin Writeln('E3 AnsiString'); end;
procedure E3(const A: array of Char); overload; begin Writeln('E3 Char'); end;
procedure E4(const A: array of AnsiChar); overload; begin Writeln('E4 AnsiChar'); end;
procedure E4(const A: array of AnsiString); overload; begin Writeln('E4 AnsiString'); end;
procedure E5(const A: array of WideString); overload; begin Writeln('E5 WideString'); end;
procedure E5(const A: array of AnsiString); overload; begin Writeln('E5 AnsiString'); end;
procedure E6(const A: array of UTF8String); overload; begin Writeln('E6 UTF8String'); end;
procedure E6(const A: array of PChar); overload; begin Writeln('E6 PChar'); end;
procedure E7(const A: array of ShortString); overload; begin Writeln('E7 ShortString'); end;
procedure E7(const A: array of PAnsiChar); overload; begin Writeln('E7 PAnsiChar'); end;
procedure E8(const A: array of RawByteString); overload; begin Writeln('E8 RawByteString'); end;
procedure E8(const A: array of ShortString); overload; begin Writeln('E8 ShortString'); end;
procedure E9(const A: array of PAnsiChar); overload; begin Writeln('E9 PAnsiChar'); end;
procedure E9(const A: array of string); overload; begin Writeln('E9 string'); end;

const
  CP: Pointer = 0;

var
  L: Int64;
  U: UInt64;
  V: Variant;
  P: Pointer;
  PC: PChar;
  D: TDerived;
  B: TBase;
  Ptrs: TPtrs;

begin
  L := 1; U := 1; V := 1;
  S0([L]);
  S1([L]);
  S2([L]);
  S3([L]);
  S4([L]);
  S0([U]);
  S3([U]);
  S0([V]);
  S5([V]);
  S6([V]);
  S0([300]);
  S2([300]);
  ZA(0);
  ZB(0);
  ZC(0);
  ZD(0);
  ZE(0);
  P := 1 - 1;
  PC := Integer(0);
  Writeln(P = nil, ' ', PC = nil, ' ', CP = nil);
  LA([0]);
  LC([0]);
  LD([0]);
  LE([0]);
  LG([0]);
  LH([0]);
  LI([0]);
  LJ([0]);
  LK([(0)]);
  Ptrs := [0, nil];
  Writeln(Length(Ptrs), ' ', Ptrs[0] = nil);
  D := nil; B := nil; P := nil;
  NA([P]);
  NA([nil, D]);
  NA([D, nil]);
  NA([P, D]);
  NA([P, nil]);
  NB([P]);
  NB([nil, D]);
  ND([P]);
  ND([nil, B]);
  PA([P0]);
  E1([]);
  E2([]);
  E3([]);
  E4([]);
  E5([]);
  E6([]);
  E7([]);
  E8([]);
  E9([]);
end.

(* Output:
S0 TInts
S1 TBytes
S2 const
S3 TInt64s
S4 open Int64
S0 TInts
S3 TInt64s
S0 TInts
S5 TVars
S6 open Variant
S0 TInts
S2 const
ZA PChar
ZB PInt
ZC Variant
ZD Double
ZE Pointer
TRUE TRUE TRUE
LA open PChar
LC open PChar
LD open Pointer
LE open PChar
LG open Pointer
LH open PInt
LI TInts
LJ open Integer
LK 1 TRUE
2 TRUE
NA open TDerived
NA open TDerived
NA open TDerived
NA open TDerived
NA open TDerived
NB open TDerived
NB open TDerived
ND open TBase
ND open TBase
PA open TProc
E1 string
E2 AnsiChar
E3 Char
E4 AnsiString
E5 WideString
E6 PChar
E7 PAnsiChar
E8 RawByteString
E9 PAnsiChar
*)
