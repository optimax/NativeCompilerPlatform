program NestedTypeScopes;

{$APPTYPE CONSOLE}

{ How a class's or record's declaration and its methods look names up, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: A
  Unit's Type Before an Inherited Nested Type of Its Name"): in the declaration (its fields', parameters' and properties'
  types, its constants, its nested types) the unit's own declarations first, then the type's own members and its
  enclosing types', then the units used, never an ancestor's members (Vcl.Buttons' TBitBtn.FStyle: TButtonStyle is the
  unit's type, not TCustomButton's nested one); in a method's body the type's members and its ancestors' first. Each line
  prints how many values the enumeration it found has, or a constant's or an array's size. The output is dcc64's. }

uses System.SysUtils, NestedScopesBase;

const
  Limit = 10;

type
  TStyle = (usAuto, usOld, usNew);
  TSecond = (s1, s2, s3);

  TSameBase = class
  public
    type
      TOwn = (oA, oB);
      TSecond = (z1, z2, z3, z4, z5, z6);
  end;

  TDerived = class(TBase)
  private
    FStyle: TStyle;
    FOther: TOther;
    FArr: array[0..Limit] of Byte;
  public
    function Param(A: TStyle): Integer;
    function Report: string;
  end;

  TSameDerived = class(TSameBase)
  private
    FSecond: TSecond;
  public
    function Report: string;
  end;

  TOwnA = class
  public
    type
      TStyle = (aOne, aTwo, aThree, aFour);
    var
      FSame: TStyle;
  private
    FStyle: TStyle;
  public
    function Param(A: TStyle): Integer;
    function Report: string;
  end;

  TOwnB = class
  private
    type
      TLocal = (bOne, bTwo, bThree, bFour, bFive);
  private
    FLocal: TLocal;
  public
    function Report: string;
  end;

  TOwnC = class
  public
    type
      TStyle = (cOne, cTwo, cThree, cFour, cFive, cSix);
      TArr = array[TStyle] of Byte;
      TThird = (coOne, coTwo);
    const
      Size = 3;
  private
    FArr: TArr;
    FPtr: ^TStyle;
    FThird: TThird;
    FOwnArr: array[0..Size] of Byte;
  public
    function Report: string;
  end;

  TOuter = class
  public
    type
      TKind = (okOne, okTwo, okThree, okFour, okFive, okSix, okSeven);
      TStyle = (osOne, osTwo, osThree, osFour, osFive, osSix, osSeven, osEight);
      TInner = class
      public
        FKind: TKind;
        FStyle: TStyle;
        FOther: TOther;
        function Report: string;
      end;
  end;

  TRec = record
    type
      TStyle = (rOne, rTwo, rThree, rFour, rFive, rSix, rSeven, rEight, rNine);
      TLocal = (rlA, rlB, rlC, rlD, rlE, rlF, rlG, rlH, rlI, rlJ);
    var
      FStyle: TStyle;
      FLocal: TLocal;
      FOther: TOther;
  end;

  TProps = class(TBase)
  private
    FStyle: TStyle;
    function GetValue: Integer;
  public
    property Style: TStyle read FStyle;
    property Value: Integer read GetValue stored False;
    property Field2: Integer read Field;
  end;

function TDerived.Param(A: TStyle): Integer;
begin
  Result := Ord(High(A)) + 1;
end;

function TDerived.Report: string;
var
  S: TStyle;
  K: TKind;
begin
  S := High(S);
  K := High(K);
  Result := 'derived field ' + IntToStr(Ord(High(FStyle)) + 1) + ' local ' + IntToStr(Ord(S) + 1) + ' kind ' +
    IntToStr(Ord(K) + 1) + ' other ' + IntToStr(Ord(High(FOther)) + 1) + ' arr ' + IntToStr(SizeOf(FArr)) + ' limit ' +
    IntToStr(Limit) + ' param ' + IntToStr(Param(FStyle));
end;

function TSameDerived.Report: string;
var
  S: TSecond;
  O: TOwn;
begin
  S := High(S);
  O := High(O);
  Result := 'same field ' + IntToStr(Ord(High(FSecond)) + 1) + ' local ' + IntToStr(Ord(S) + 1) + ' own ' +
    IntToStr(Ord(O) + 1);
end;

function TOwnA.Param(A: TStyle): Integer;
begin
  Result := Ord(High(A)) + 1;
end;

function TOwnA.Report: string;
var
  S: TStyle;
begin
  S := High(S);
  Result := 'own same ' + IntToStr(Ord(High(FSame)) + 1) + ' field ' + IntToStr(Ord(High(FStyle)) + 1) + ' param ' +
    IntToStr(Param(FStyle)) + ' local ' + IntToStr(Ord(S) + 1);
end;

function TOwnB.Report: string;
begin
  Result := 'own only ' + IntToStr(Ord(High(FLocal)) + 1);
end;

function TOwnC.Report: string;
begin
  Result := 'own nested arr ' + IntToStr(SizeOf(FArr)) + ' ptr ' + IntToStr(SizeOf(FPtr^)) + ' third ' +
    IntToStr(Ord(High(FThird)) + 1) + ' own arr ' + IntToStr(SizeOf(FOwnArr));
end;

function TOuter.TInner.Report: string;
begin
  Result := 'inner kind ' + IntToStr(Ord(High(FKind)) + 1) + ' style ' + IntToStr(Ord(High(FStyle)) + 1) + ' other ' +
    IntToStr(Ord(High(FOther)) + 1);
end;

function TProps.GetValue: Integer;
begin
  Result := 42;
end;

var
  D: TDerived;
  R: TRec;
  P: TProps;
begin
  D := TDerived.Create;
  Writeln(D.Report);
  D.Free;
  Writeln(TSameDerived.Create.Report);
  Writeln(TOwnA.Create.Report);
  Writeln(TOwnB.Create.Report);
  Writeln(TOwnC.Create.Report);
  Writeln(TOuter.TInner.Create.Report);
  R.FStyle := High(R.FStyle);
  Writeln('record style ', Ord(High(R.FStyle)) + 1, ' local ', Ord(High(R.FLocal)) + 1, ' other ', Ord(High(R.FOther)) + 1);
  P := TProps.Create;
  P.Field := 9;
  Writeln('props style ', Ord(High(P.Style)) + 1, ' value ', P.Value, ' field ', P.Field2);
  P.Free;
end.

(* Output:
derived field 3 local 2 kind 4 other 5 arr 11 limit 7 param 3
same field 3 local 6 own 2
own same 3 field 3 param 3 local 4
own only 5
own nested arr 3 ptr 1 third 2 own arr 4
inner kind 7 style 3 other 5
record style 3 local 10 other 5
props style 3 value 42 field 9
*)
