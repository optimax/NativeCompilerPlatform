program GenericArgumentTypes;
{ Arguments that give one type parameter of a generic routine two types, as dcc64 37.0 reports them (TO-DO-PAS "Native
  Pascal: E2532 for a Generic Method's Arguments of Different Types"): E2532 at the call where two arguments give it types
  that are not one (integers of different sizes, signs or bounds, a type declared as Integer, objects of different classes,
  an ancestor's among them, interfaces, class references, strings and characters of different kinds, reals, pointers, records,
  two anonymous dynamic arrays declared apart, a named one beside another, the same anonymous pointer or static array twice,
  nil beside an object, nil a TObject to a class constraint), to value, const and var parameters, an open array's elements
  too; none where they are one (an alias, NativeInt and Int64, a string constant beside a string, a Char constant beside a
  Char, a real constant beside an Extended, an anonymous array beside a TArray<Integer> or another generic type's array, an
  array of strings twice), nor with the type argument written. GenericOverloadArguments has them among overloads. }

{$APPTYPE CONSOLE}

uses
  System.Classes, System.SyncObjs;

type
  TUtil = class
    class procedure Two<T>(X, Y: T);
    class procedure TwoC<T>(const X, Y: T);
    class procedure VarTwo<T>(var X: T; Y: T);
    class procedure VarVar<T>(var X, Y: T);
    class procedure ElemTwo<T>(const A: array of T; Y: T);
    class procedure Elems<T>(const A, B: array of T);
    class procedure Three<T>(X, Y, Z: T);
    class procedure Pair<T, U>(X: T; Y: U; Z: T);
    class function CmpX<T: class>(var Target: T; Value, Comparand: T): T;
    class function Get<T>(X, Y: T): T;
  end;
  TFoo = class end;
  TBar = class(TFoo) end;
  TBaz = class end;
  TCount = type Integer;
  TInt = Integer;
  TR = 0..127;
  TR4 = -5..70000;
  IFoo = interface end;
  IBar = interface(IFoo) end;
  TImpl = class(TInterfacedObject, IFoo) end;
  TFooClass = class of TFoo;
  TBarClass = class of TBar;
  TColor = (cRed, cGreen, cBlue);
  TShade = cRed..cGreen;
  TRec = record X: Integer end;
  TRec2 = record X: Integer end;
  TMy<T> = array of T;
  TInts = array of Integer;
  TOver = class
    class procedure Ov(X, Y: Integer); overload;
    class procedure Ov<T>(X, Y: T); overload;
    class procedure Ov3(X, Y: Integer); overload;
    class procedure Ov3<T: class>(X, Y: T); overload;
    class procedure Ov4(X: Integer; Y: Byte); overload;
    class procedure Ov4<T>(X, Y: T); overload;
    class procedure Ov5(X, Y: Integer); overload;
    class procedure Ov5<T: record>(X, Y: T); overload;
    class procedure OvL(X: Integer); overload;
    class procedure OvL<T>(const A: array of T); overload;
    class procedure OvS(X, Y: string); overload;
    class procedure OvS<T>(X, Y: T); overload;
    class procedure OvC(X, Y: Char); overload;
    class procedure OvC<T>(X, Y: T); overload;
    class procedure OvO(X, Y: TFoo); overload;
    class procedure OvO<T>(X, Y: T); overload;
    class procedure OvT(X, Y: TObject); overload;
    class procedure OvT<T>(X, Y: T); overload;
    class procedure OvF(X, Y: IFoo); overload;
    class procedure OvF<T>(X, Y: T); overload;
    class procedure OvP(X, Y: Pointer); overload;
    class procedure OvP<T>(X, Y: T); overload;
    class procedure OvPI(X, Y: PInteger); overload;
    class procedure OvPI<T>(X, Y: T); overload;
    class procedure OvD(X, Y: Double); overload;
    class procedure OvD<T>(X, Y: T); overload;
    class procedure OvE(X, Y: Extended); overload;
    class procedure OvE<T>(X, Y: T); overload;
    class procedure OvB(X, Y: Boolean); overload;
    class procedure OvB<T>(X, Y: T); overload;
    class procedure OvV(X, Y: Variant); overload;
    class procedure OvV<T>(X, Y: T); overload;
    class procedure OvK(X, Y: TClass); overload;
    class procedure OvK<T>(X, Y: T); overload;
    class procedure OvR(var X: Integer; Y: Integer); overload;
    class procedure OvR<T>(var X: T; Y: T); overload;
  end;

class procedure TUtil.Two<T>(X, Y: T); begin end;
class procedure TUtil.TwoC<T>(const X, Y: T); begin end;
class procedure TUtil.VarTwo<T>(var X: T; Y: T); begin end;
class procedure TUtil.VarVar<T>(var X, Y: T); begin end;
class procedure TUtil.ElemTwo<T>(const A: array of T; Y: T); begin end;
class procedure TUtil.Elems<T>(const A, B: array of T); begin end;
class procedure TUtil.Three<T>(X, Y, Z: T); begin end;
class procedure TUtil.Pair<T, U>(X: T; Y: U; Z: T); begin end;
class function TUtil.CmpX<T>(var Target: T; Value, Comparand: T): T; begin Result := Target end;
class function TUtil.Get<T>(X, Y: T): T; begin Result := X end;
class procedure TOver.Ov(X, Y: Integer); begin end;
class procedure TOver.Ov<T>(X, Y: T); begin end;
class procedure TOver.Ov3(X, Y: Integer); begin end;
class procedure TOver.Ov3<T>(X, Y: T); begin end;
class procedure TOver.Ov4(X: Integer; Y: Byte); begin end;
class procedure TOver.Ov4<T>(X, Y: T); begin end;
class procedure TOver.Ov5(X, Y: Integer); begin end;
class procedure TOver.Ov5<T>(X, Y: T); begin end;
class procedure TOver.OvL(X: Integer); begin end;
class procedure TOver.OvL<T>(const A: array of T); begin end;
class procedure TOver.OvS(X, Y: string); begin end;
class procedure TOver.OvS<T>(X, Y: T); begin end;
class procedure TOver.OvC(X, Y: Char); begin end;
class procedure TOver.OvC<T>(X, Y: T); begin end;
class procedure TOver.OvO(X, Y: TFoo); begin end;
class procedure TOver.OvO<T>(X, Y: T); begin end;
class procedure TOver.OvT(X, Y: TObject); begin end;
class procedure TOver.OvT<T>(X, Y: T); begin end;
class procedure TOver.OvF(X, Y: IFoo); begin end;
class procedure TOver.OvF<T>(X, Y: T); begin end;
class procedure TOver.OvP(X, Y: Pointer); begin end;
class procedure TOver.OvP<T>(X, Y: T); begin end;
class procedure TOver.OvPI(X, Y: PInteger); begin end;
class procedure TOver.OvPI<T>(X, Y: T); begin end;
class procedure TOver.OvD(X, Y: Double); begin end;
class procedure TOver.OvD<T>(X, Y: T); begin end;
class procedure TOver.OvE(X, Y: Extended); begin end;
class procedure TOver.OvE<T>(X, Y: T); begin end;
class procedure TOver.OvB(X, Y: Boolean); begin end;
class procedure TOver.OvB<T>(X, Y: T); begin end;
class procedure TOver.OvV(X, Y: Variant); begin end;
class procedure TOver.OvV<T>(X, Y: T); begin end;
class procedure TOver.OvK(X, Y: TClass); begin end;
class procedure TOver.OvK<T>(X, Y: T); begin end;
class procedure TOver.OvR(var X: Integer; Y: Integer); begin end;
class procedure TOver.OvR<T>(var X: T; Y: T); begin end;

const
  CB: Byte = 5;
  KB = Byte(5);

var
  I, I2: Integer; B: Byte; SI: ShortInt; W: Word; C: Cardinal; L: Int64; U64: UInt64; NI: NativeInt; NU: NativeUInt;
  O, O2: TFoo; Bar: TBar; Baz: TBaz; Obj: TObject; L1, L2: TList; SL: TStringList;
  S: string; AS1: AnsiString; WS: WideString; US: UnicodeString; SS: ShortString;
  Ch: Char; AC: AnsiChar; WC: WideChar; CA: array[0..3] of Char;
  D: Double; Sg: Single; E: Extended; Cu: Currency;
  P: Pointer; PI: PInteger; PB: PByte; PC: PChar; PWC: PWideChar;
  Cnt: TCount; Ti: TInt; R: TR; R4: TR4;
  IF1: IFoo; IB: IBar; II: IInterface; Impl: TImpl;
  FC: TFooClass; BC: TBarClass; TC: TClass;
  Col: TColor; Sh: TShade;
  Rec: TRec; Rec2: TRec2;
  IA: array of Integer; BA: array of Byte; TIA: TArray<Integer>; IA2: array of Integer; MY: TMy<Integer>; TN: TInts;
  Q, Q2: ^Integer; Q3: ^Integer;
  SA, SA2: array[0..1] of Integer; SA3: array[0..1] of Integer; SSA: array[0..1] of string;
  Bo: Boolean; BB: ByteBool; V: Variant;

begin
  TUtil.Two(I, B);
  TUtil.Two(B, I);
  TUtil.Two(I, L);
  TUtil.Two(I, SI);
  TUtil.Two(I, C);
  TUtil.Two(L, U64);
  TUtil.Two(NI, L);
  TUtil.Two(L, NI);
  TUtil.Two(NU, U64);
  TUtil.Two(I, Cnt);
  TUtil.Two(I, Ti);
  TUtil.Two(I, R);
  TUtil.Two(W, B);
  TUtil.Two(O, Bar);
  TUtil.Two(Bar, O);
  TUtil.Two(O, Baz);
  TUtil.Two(O, O2);
  TUtil.Two(Obj, O);
  TUtil.Two(L1, SL);
  TUtil.Two(S, AS1);
  TUtil.Two(S, WS);
  TUtil.Two(S, US);
  TUtil.Two(S, SS);
  TUtil.Two(S, 'abc');
  TUtil.Two(AS1, 'abc');
  TUtil.Two(SS, 'abc');
  TUtil.Two(S, 'a');
  TUtil.Two('a', S);
  TUtil.Two(Ch, 'ab');
  TUtil.Two(S, Ch);
  TUtil.Two(Ch, 'a');
  TUtil.Two(Ch, #65);
  TUtil.Two(AC, 'a');
  TUtil.Two(Ch, AC);
  TUtil.Two(Ch, WC);
  TUtil.Two(D, Sg);
  TUtil.Two(D, 1.5);
  TUtil.Two(E, 1.5);
  TUtil.Two(D, I);
  TUtil.Two(Cu, D);
  TUtil.Two(P, PI);
  TUtil.Two(PI, PB);
  TUtil.Two(PC, PWC);
  TUtil.Two(@I, PI);
  TUtil.Two(PI, @I);
  TUtil.Two(IF1, IB);
  TUtil.Two(IF1, II);
  TUtil.Two(FC, BC);
  TUtil.Two(Col, Sh);
  TUtil.Two(cRed, Col);
  TUtil.Two(cRed, Sh);
  TUtil.Two(Rec, Rec2);
  TUtil.Two(Bo, BB);
  TUtil.Two(True, Bo);
  TUtil.Two(V, I);
  TUtil.Two(Integer(5), B);
  TUtil.Two(I, I2);
  TUtil.Two(IA, BA);
  TUtil.Two(IA, TIA);
  TUtil.Two(IA, IA2);
  TUtil.Two(IA, IA);
  TUtil.Two(IA, MY);
  TUtil.Two(MY, TIA);
  TUtil.Two(IA, TN);
  TUtil.Two(TN, TIA);
  TUtil.Two(Q, Q);
  TUtil.Two(Q, Q2);
  TUtil.Two(Q, Q3);
  TUtil.Two(Q, PI);
  TUtil.Two(SA, SA);
  TUtil.Two(SA, SA2);
  TUtil.Two(SA, SA3);
  TUtil.Two(SSA, SSA);
  TUtil.TwoC(I, B);
  TUtil.VarTwo(I, B);
  TUtil.VarVar(I, B);
  TUtil.VarVar(Q, Q);
  TUtil.VarTwo(O, Bar);
  TUtil.ElemTwo(IA, B);
  TUtil.ElemTwo([5], I);
  TUtil.ElemTwo([I], B);
  TUtil.ElemTwo(BA, I);
  TUtil.Elems(IA, BA);
  TUtil.Elems([1], [300]);
  TUtil.Three(I, I, B);
  TUtil.Three(I, B, I);
  TUtil.Pair(I, B, B);
  TUtil.Pair(I, B, I);
  TUtil.CmpX(L1, L2, nil);
  TUtil.CmpX(Obj, L1, nil);
  TUtil.CmpX(L1, SL, L1);
  TUtil.CmpX<TList>(L1, L2, nil);
  TUtil.CmpX(O, Bar, Bar);
  I := TUtil.Get(I, B);
  TUtil.Two<Integer>(I, B);
end.
