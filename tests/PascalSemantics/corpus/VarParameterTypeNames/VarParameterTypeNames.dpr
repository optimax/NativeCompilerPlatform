program VarParameterTypeNames;

{$APPTYPE CONSOLE}

{ A var or out argument of another type than its parameter's is E2033 naming the parameter's type and the argument's, as
  dcc64 37.0 names them there (TO-DO-PAS "Native Pascal: E2033 Naming the Two Types", its probes), each on dcc64's line:
  ordinals, reals, strings, records, classes, class references, pointers, procedural types and declared types of each; a
  type of no name as E2014 names it (':4', 'array[0..2] of Integer', 'Set', 'Pointer', 'Procedure of object'), a routine's
  local type after the routine's path, another unit's without the unit's name; System's NativeInt and PChar by the types
  they are on Win64; a subrange of no name as dcc64 names it in E2033 alone ('1..5', 'unsigned 8-bit integer', 'eB..eB of
  TEnum', '97..122 of AnsiChar', '1..1 of Boolean'). An alias of the parameter's type is its type, no error. }

uses System.Generics.Collections, VarParameterTypeNamesUnit;

type
  TMyInt = Integer;
  TMyByte = type Byte;
  TRec = record A: Integer; end;
  TRec2 = record A: Integer; end;
  TC = class
  type
    TN = record B: Integer; end;
    procedure Meth;
  end;
  TD = class(TC) end;
  TCK = class of TC;
  TDK = class of TD;
  PInt = ^Integer;
  PByte2 = ^Byte;
  TProcA = procedure(X: Integer);
  TProcB = procedure(X: Integer);
  TFuncA = function: Integer;
  TMethA = procedure of object;
  TEnum = (eA, eB, eC, eD);
  TSub = 1..10;
  TSet = set of TEnum;
  TArr = array[0..2] of Integer;
  TDyn = array of Integer;
  TStr10 = string[10];
  TMyStr = type string;
  TMyReal = type Double;
  TG<T> = record V: T; end;

procedure VI(var X: Integer); begin end;
procedure VB(var X: Byte); begin end;
procedure OI(out X: Integer); begin end;
procedure VD(var X: Double); begin end;
procedure VS(var X: string); begin end;
procedure VAS(var X: AnsiString); begin end;
procedure VR(var X: TRec); begin end;
procedure OR2(out X: TRec); begin end;
procedure VC(var X: TC); begin end;
procedure VCK(var X: TCK); begin end;
procedure VP(var X: PInt); begin end;
procedure VPtr(var X: Pointer); begin end;
procedure VPA(var X: TProcA); begin end;
procedure VFA(var X: TFuncA); begin end;
procedure VMA(var X: TMethA); begin end;
procedure VE(var X: TEnum); begin end;
procedure VSet(var X: TSet); begin end;
procedure VArr(var X: TArr); begin end;
procedure VDyn(var X: TDyn); begin end;
procedure VMyByte(var X: TMyByte); begin end;
procedure VStr10(var X: TStr10); begin end;
procedure VMyStr(var X: TMyStr); begin end;
procedure VMyReal(var X: TMyReal); begin end;
procedure VCh(var X: Char); begin end;
procedure VSub(var X: TSub); begin end;
procedure VVar(var X: Variant); begin end;
procedure VIntf(var X: IInterface); begin end;
procedure VPAC(var X: PAnsiChar); begin end;
procedure VN(var X: TC.TN); begin end;
procedure VG(var X: TG<Integer>); begin end;
procedure VL(var X: TList<Integer>); begin end;
procedure VNI(var X: NativeInt); begin end;
procedure VUN(var X: TUC.TUN); begin end;

procedure TC.Meth;
type
  TML = record A: Integer; end;
var
  M: TML;
  MA: record Q: Integer end;
begin
  VR(M);
  VR(MA);
end;

procedure Local;
type
  TLR = record A: Integer; end;
var
  L: TLR;
  LA: record Q: Integer end;
  LS: array[1..3] of record Z: Byte end;
begin
  VR(L);
  VR(LA);
  VR(LS);
end;

procedure Ov(X: Integer); overload;
type
  TOR = record A: Integer; end;
var
  O: TOR;
begin
  VR(O);
end;

procedure Ov(X: string); overload; begin end;

var
  I: Integer; B: Byte; MI: TMyInt; MB: TMyByte; D: Double; S: Single; Ex: Extended; Cu: Currency; W: Word;
  Card: Cardinal; I64: Int64; NI: NativeInt; NU: NativeUInt;
  Str: string; AStr: AnsiString; WS: WideString; SS: ShortString; S10: TStr10; MS: TMyStr; MR: TMyReal; S20: string[20];
  R: TRec; R2: TRec2; C: TC; DD: TD; CK: TCK; DK: TDK; P: PInt; PB: PByte2; Ptr: Pointer; O: TObject; Cls: TClass;
  PA: TProcA; PBB: TProcB; FA: TFuncA; MA: TMethA; PAn: procedure; PM: procedure of object;
  E: TEnum; St: TSet; Ar: TArr; Dy: TDyn; Ch: Char; AC: AnsiChar; Sb: TSub; V: Variant; Intf: IInterface;
  PAnon: ^Integer; ArAnon: array[0..2] of Integer; DyAnon: array of Integer; RecAnon: record A: Integer end;
  EnAnon: (xA, xB); SetAnon: set of Byte; PC: PChar; N: TC.TN; G: TG<Byte>; GN: TG<NativeInt>; L: TList<Byte>;
  UR: TURec; Arr: array[1..3] of TURec;
  I1: 1..5; I2: 0..255; I3: -128..127; I4: 0..65535; I5: 0..127; I6: -2147483648..2147483647;
  E1: eB..eD; C1: 'a'..'z'; C2: #128..#300; B1: True..True; B2: False..True;
begin
  VI(B);
  VB(I);
  OI(B);
  VI(W);
  VI(Card);
  VI(I64);
  VI(MB);
  VMyByte(B);
  VI(D);
  VD(S);
  VD(Ex);
  VD(Cu);
  VD(MR);
  VMyReal(D);
  VS(AStr);
  VS(WS);
  VS(SS);
  VS(S10);
  VS(S20);
  VS(MS);
  VMyStr(Str);
  VAS(Str);
  VStr10(SS);
  VR(R2);
  VR(RecAnon);
  VC(DD);
  VC(O);
  VCK(DK);
  VCK(Cls);
  VP(PB);
  VP(Ptr);
  VPtr(P);
  VP(PAnon);
  VPA(PBB);
  VPA(FA);
  VFA(PA);
  VMA(PA);
  VR(PAn);
  VR(PM);
  VE(EnAnon);
  VE(I);
  VSet(SetAnon);
  VArr(ArAnon);
  VDyn(DyAnon);
  VCh(AC);
  VSub(I);
  VI(Sb);
  VVar(I);
  VIntf(C);
  VI(Ch);
  VC(Intf);
  VI(MI);
  VI(NI);
  VI(NU);
  VPAC(PC);
  VR(N);
  VN(UR);
  VG(G);
  VG(GN);
  VL(L);
  VNI(I);
  VR(UR);
  VR(UAnon);
  VUN(N);
  VR(Arr);
  OR2(I1);
  OR2(I2);
  OR2(I3);
  OR2(I4);
  OR2(I5);
  OR2(I6);
  OR2(E1);
  OR2(C1);
  OR2(C2);
  OR2(B1);
  OR2(B2);
end.
