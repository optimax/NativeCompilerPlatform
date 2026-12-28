program GenericTypeTypedConstants;
{ Typed constants declared directly inside generic classes and generic records, each instance's own, as dcc64 37.0 gives them
  (TO-DO-PAS "Native Pascal: A Typed Constant a Generic Type Declares, Each Instance's Own, as dcc64"): read-only ones of
  SizeOf(T) expressions (ordinal, Byte wrapped, Int64, Double, Char, string, record, static array, pointer, procedural,
  class reference, dynamic array nil, pointer to T nil); writable ones (J+) of ordinal, record, static array, short string
  and long string; accessed from outside through the type and through variables, and from inside instance, virtual, class and
  static methods (bare, Self., Type<T>., another closed instance, var parameter, pointer, absolute local); inherited generic
  classes and closed descendants sharing the ancestor instance's storage; nested plain and generic types in a generic class;
  a custom managed generic record's Initialize and Finalize operators; constant-range and anonymous-array sharing; and a unit
  built from source and as a .nlib. The output is dcc64's, at -O0 and -O2 alike. Written for these checks. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils,
  GenericTypeTypedConstantsUnit;

type
  TRec3 = record
    A, B, C: Int64;
  end;

  TMyProc = procedure(X: Integer);

  TKindBase = class end;
  TKindDerived = class(TKindBase) end;
  TKindClass = class of TKindBase;

var
  GVal: Integer = 77;

procedure MyProc(X: Integer);
begin
  WriteLn('MyProc ', X);
end;

procedure Doubled(var N: Integer);
begin
  N := N * 2;
end;

type
  TCls<T> = class
  public
    const
      TS: Integer = SizeOf(T) * 2;
      TR: TPt = (X: SizeOf(T); Y: SizeOf(T) * 2 + 3);
      TA: array[0..2] of Integer = (SizeOf(T), SizeOf(T) * 2, SizeOf(T) * 2 + 1);
      TCh: Char = Chr(SizeOf(T) + 64);
      TStr: string = 'hello';
      TB: Byte = SizeOf(T) * 100;
      TI64: Int64 = SizeOf(T) * 2000000000;
      TD: Double = SizeOf(T) / 2;
      GP: PInteger = @GVal;
      Pr: TMyProc = MyProc;
      KC: TKindClass = TKindDerived;
      Arr: TArray<T> = nil;
      Ptr: ^T = nil;
    {$J+}
    const
      Counter: Integer = 10;
      WRec: TPt = (X: 1; Y: SizeOf(T));
      WArr: array[0..1] of Integer = (100, 200);
      WSS: string[10] = 'a';
      WStr: string = 'init';
    {$J-}
    function ReadAll: string;
    function Bump: Integer;
    function BumpViaOverlay: Integer;
    class function ClassBump: Integer;
    class function StaticBump: Integer; static;
  end;

  TBox<T> = record
    V: T;
    const
      TS: Integer = SizeOf(T) * 3;
      TR: TPt = (X: SizeOf(T); Y: SizeOf(T) * 3 + 1);
    {$J+}
    const
      Counter: Integer = 50;
      WRec: TPt = (X: 2; Y: SizeOf(T));
      WArr: array[0..1] of Integer = (10, 20);
    {$J-}
    function ReadAll: string;
    function Bump: Integer;
    class function ClassBump: Integer; static;
  end;

  TManagedRec<T> = record
    V: T;
    {$J+}
    const
      InitCount: Integer = 0;
    {$J-}
    class operator Initialize(out Dest: TManagedRec<T>);
    class operator Finalize(var Dest: TManagedRec<T>);
  end;

  TBase<T> = class
  public
    const
      BaseTS: Integer = SizeOf(T) * 10;
    {$J+}
    const
      BaseCounter: Integer = 100;
    {$J-}
    function GetBase: Integer; virtual;
  end;

  TSub<T> = class(TBase<T>)
  public
    const
      SubTS: Integer = SizeOf(T) * 100;
    function GetBase: Integer; override;
    class function BumpBaseFromSub: Integer;
  end;

  TClosedSub = class(TBase<Integer>)
  public
    class function BumpBaseFromClosed: Integer;
  end;

  TOuter<T> = class
  public
    type
      TInner = record
        const
          IC: Integer = SizeOf(T) * 5;
        {$J+}
        const
          IW: Integer = 10;
        {$J-}
      end;
      TInnerGen<U> = record
        const
          IGC: Integer = SizeOf(T) * 10 + SizeOf(U);
        {$J+}
        const
          IGW: Integer = 20;
        {$J-}
      end;
  end;

  TShareBox<T> = record
    {$J+}
    const
      W: Integer = 10;
    {$J-}
  end;

  TShareHelper = class
    class procedure Bump<T>(X: T); static;
  end;

function TCls<T>.ReadAll: string;
begin
  Result := Format('TS=%d TR=%d,%d TA=%d,%d,%d TCh=%s TStr=%s TB=%d TI64=%d TD=%.2f GP^=%d KC=%s Arr=%d Ptr=%s',
    [TS, TR.X, TR.Y, TA[0], TA[1], TA[2], TCh, TStr, TB, TI64, TD, GP^, KC.ClassName, Length(Arr), BoolToStr(Ptr = nil, True)]);
end;

function TCls<T>.Bump: Integer;
begin
  Inc(Counter, SizeOf(T));
  Self.Counter := Self.Counter + 1;
  TCls<T>.Counter := TCls<T>.Counter + 10;
  WRec.X := WRec.X + 1;
  WRec.Y := WRec.Y + SizeOf(T);
  WArr[0] := WArr[0] + 1;
  WArr[1] := WArr[1] + SizeOf(T);
  WSS := WSS + 'b';
  WStr := WStr + '!';
  Result := Counter;
end;

function TCls<T>.BumpViaOverlay: Integer;
var
  A: Integer absolute Counter;
begin
  A := A + 3;
  Result := Counter;
end;

class function TCls<T>.ClassBump: Integer;
begin
  Counter := Counter + 100;
  Result := Counter;
end;

class function TCls<T>.StaticBump: Integer;
begin
  Counter := Counter + 1000;
  Result := Counter;
end;

function TBox<T>.ReadAll: string;
begin
  Result := Format('TS=%d Self=%d Own=%d Byte=%d TR=%d,%d', [TS, Self.TS, TBox<T>.TS, TBox<Byte>.TS, TR.X, TR.Y]);
end;

function TBox<T>.Bump: Integer;
begin
  Inc(Counter, SizeOf(T));
  WRec.X := WRec.X * 2;
  WArr[0] := WArr[0] + SizeOf(T);
  Result := Counter;
end;

class function TBox<T>.ClassBump: Integer;
begin
  Counter := Counter + 10;
  Result := Counter;
end;

class operator TManagedRec<T>.Initialize(out Dest: TManagedRec<T>);
begin
  Inc(InitCount);
end;

class operator TManagedRec<T>.Finalize(var Dest: TManagedRec<T>);
begin
  Inc(InitCount, 100);
end;

function TBase<T>.GetBase: Integer;
begin
  Result := BaseTS + BaseCounter;
end;

function TSub<T>.GetBase: Integer;
begin
  Result := inherited GetBase + SubTS;
end;

class function TSub<T>.BumpBaseFromSub: Integer;
begin
  Inc(BaseCounter, 5);
  Result := BaseCounter;
end;

class function TClosedSub.BumpBaseFromClosed: Integer;
begin
  Inc(BaseCounter, 7);
  Result := BaseCounter;
end;

class procedure TShareHelper.Bump<T>(X: T);
begin
  TShareBox<T>.W := TShareBox<T>.W + 1;
  WriteLn('Share ', SizeOf(T), ' ', TShareBox<T>.W);
end;

procedure RunManaged;
var
  M1, M2: TManagedRec<Integer>;
  MB: TManagedRec<Byte>;
begin
  M1.V := 1;
  M2.V := 2;
  MB.V := 3;
  WriteLn('InManaged: ', TManagedRec<Integer>.InitCount, ' ', TManagedRec<Byte>.InitCount);
end;

var
  CI: TCls<Integer>;
  CB: TCls<Byte>;
  CR: TCls<TRec3>;
  BI: TBox<Integer>;
  BB: TBox<Byte>;
  SI: TBase<Integer>;
  SB: TBase<Byte>;
  UI: TUnitBox<Integer>;
  UB: TUnitBox<Byte>;
  CW: TUnitCls<Word>;
  CUB: TUnitCls<Byte>;
  P: PInteger;
  A1: array of Integer;
  A2: TArray<Integer>;
begin
  WriteLn('-- classes');
  CI := TCls<Integer>.Create;
  CB := TCls<Byte>.Create;
  CR := TCls<TRec3>.Create;
  WriteLn('CI: ', CI.ReadAll);
  WriteLn('CB: ', CB.ReadAll);
  WriteLn('CR: ', CR.ReadAll);
  TCls<Byte>.Pr(42);
  WriteLn('Out Cls: ', TCls<Integer>.TS, ' ', TCls<Byte>.TS, ' ', TCls<Int64>.TS, ' ', CI.TS, ' ', CB.TS);
  WriteLn('Bump CI: ', CI.Bump, ' ', TCls<Integer>.Counter, ' ', TCls<Integer>.WRec.X, ',', TCls<Integer>.WRec.Y,
    ' ', TCls<Integer>.WArr[0], ',', TCls<Integer>.WArr[1], ' ', TCls<Integer>.WSS, ' ', TCls<Integer>.WStr);
  WriteLn('Bump CB: ', CB.Bump, ' ', TCls<Byte>.Counter, ' ', TCls<Byte>.WRec.X, ',', TCls<Byte>.WRec.Y,
    ' ', TCls<Byte>.WArr[0], ',', TCls<Byte>.WArr[1], ' ', TCls<Byte>.WSS, ' ', TCls<Byte>.WStr);
  TCls<Integer>.Counter := TCls<Integer>.Counter + 1;
  Doubled(TCls<Integer>.Counter);
  P := @TCls<Byte>.Counter;
  P^ := P^ + 2;
  WriteLn('After out write: ', CI.BumpViaOverlay, ' ', TCls<Integer>.Counter, ' ', TCls<Byte>.Counter);
  WriteLn('Class/Static: ', TCls<Integer>.ClassBump, ' ', TCls<Byte>.StaticBump, ' ', TCls<Integer>.Counter, ' ', TCls<Byte>.Counter);
  CI.Free;
  CB.Free;
  CR.Free;

  WriteLn('-- records');
  WriteLn('BI: ', BI.ReadAll);
  WriteLn('BB: ', BB.ReadAll);
  WriteLn('Out Box: ', TBox<Integer>.TS, ' ', TBox<Byte>.TS, ' ', BI.TS, ' ', BB.TS);
  WriteLn('Bump BI/BB: ', BI.Bump, ' ', BB.Bump, ' ', TBox<Integer>.ClassBump, ' ', TBox<Integer>.Counter, ' ', TBox<Byte>.Counter,
    ' ', BI.WArr[0], ' ', BB.WArr[0]);
  TBox<Byte>.Counter := 999;
  WriteLn('After box out write: ', BI.Counter, ' ', BB.Counter);
  RunManaged;
  WriteLn('AfterManaged: ', TManagedRec<Integer>.InitCount, ' ', TManagedRec<Byte>.InitCount);

  WriteLn('-- inheritance');
  SI := TSub<Integer>.Create;
  SB := TSub<Byte>.Create;
  WriteLn('Inh TS: ', TBase<Integer>.BaseTS, ' ', TSub<Integer>.BaseTS, ' ', TSub<Byte>.BaseTS, ' ', TClosedSub.BaseTS);
  WriteLn('Inh virtual: ', SI.GetBase, ' ', SB.GetBase);
  WriteLn('Inh counter: ', TSub<Integer>.BumpBaseFromSub, ' ', TBase<Integer>.BaseCounter, ' ',
    TClosedSub.BumpBaseFromClosed, ' ', TBase<Integer>.BaseCounter, ' ', TBase<Byte>.BaseCounter);
  WriteLn('Inh virtual after: ', SI.GetBase, ' ', SB.GetBase);
  SI.Free;
  SB.Free;

  WriteLn('-- nested');
  WriteLn('Inner: ', TOuter<Integer>.TInner.IC, ' ', TOuter<Byte>.TInner.IC);
  TOuter<Integer>.TInner.IW := 99;
  WriteLn('InnerW: ', TOuter<Integer>.TInner.IW, ' ', TOuter<Byte>.TInner.IW);
  WriteLn('InnerGen: ', TOuter<Integer>.TInnerGen<Byte>.IGC, ' ', TOuter<Byte>.TInnerGen<Int64>.IGC);
  TOuter<Integer>.TInnerGen<Byte>.IGW := 88;
  WriteLn('InnerGenW: ', TOuter<Integer>.TInnerGen<Byte>.IGW, ' ', TOuter<Integer>.TInnerGen<Integer>.IGW, ' ', TOuter<Byte>.TInnerGen<Byte>.IGW);

  WriteLn('-- sharing');
  TShareHelper.Bump(1);
  TShareHelper.Bump(300);
  TShareHelper.Bump(70000);
  TShareHelper.Bump(A1);
  TShareHelper.Bump(A2);

  WriteLn('-- the unit');
  WriteLn('UnitBox: ', UI.Bump, ' ', UnitBumpBox, ' ', UB.Bump, ' ', TUnitBox<Integer>.Counter, ' ', TUnitBox<Byte>.Counter);
  WriteLn('UnitBox TR: ', TUnitBox<Integer>.TR.X, ',', TUnitBox<Integer>.TR.Y, ' ', TUnitBox<Byte>.TR.X, ',', TUnitBox<Byte>.TR.Y);
  CW := TUnitCls<Word>.Create;
  CUB := TUnitCls<Byte>.Create;
  WriteLn('UnitCls: ', CW.VirtualBump, ' ', UnitBumpCls, ' ', CUB.VirtualBump, ' ', TUnitCls<Word>.StaticRead, ' ', TUnitCls<Byte>.StaticRead);
  CW.Free;
  CUB.Free;
end.

(* Output:
-- classes
CI: TS=8 TR=4,11 TA=4,8,9 TCh=D TStr=hello TB=144 TI64=8000000000 TD=2.00 GP^=77 KC=TKindDerived Arr=0 Ptr=True
CB: TS=2 TR=1,5 TA=1,2,3 TCh=A TStr=hello TB=100 TI64=2000000000 TD=0.50 GP^=77 KC=TKindDerived Arr=0 Ptr=True
CR: TS=48 TR=24,51 TA=24,48,49 TCh=X TStr=hello TB=96 TI64=48000000000 TD=12.00 GP^=77 KC=TKindDerived Arr=0 Ptr=True
MyProc 42
Out Cls: 8 2 16 8 2
Bump CI: 25 25 2,8 101,204 ab init!
Bump CB: 22 22 2,2 101,201 ab init!
After out write: 55 55 24
Class/Static: 155 1024 155 1024
-- records
BI: TS=12 Self=12 Own=12 Byte=3 TR=4,13
BB: TS=3 Self=3 Own=3 Byte=3 TR=1,4
Out Box: 12 3 12 3
Bump BI/BB: 54 51 64 64 51 14 11
After box out write: 64 999
InManaged: 2 1
AfterManaged: 202 101
-- inheritance
Inh TS: 40 40 10 40
Inh virtual: 540 210
Inh counter: 105 105 112 112 100
Inh virtual after: 552 210
-- nested
Inner: 20 5
InnerW: 99 10
InnerGen: 41 18
InnerGenW: 88 20 20
-- sharing
Share 1 11
Share 2 12
Share 4 13
Share 8 11
Share 8 12
-- the unit
UnitBox: 3416 3816 3104 38 31
UnitBox TR: 4,9 1,3
UnitCls: 4210 4410 4105 4410 4105
*)

(* Libraries: GenericTypeTypedConstantsUnit *)
