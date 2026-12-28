program GenericOverloadArguments;
{ Arguments that give one type parameter of a generic routine two types among overloads, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: E2532 for a Generic Method's Arguments of Different Types"; GenericArgumentTypes has them
  without overloads): none where another overload takes the arguments as they are (a constant its Integer holds, a type
  declared as Integer, a descendant's object, a PChar, a Char, an array of Char or a WideString to a string, a Double to an
  Extended, a typed pointer or nil to a pointer, a ByteBool to a Boolean, an interface's object), nor where an argument
  breaks the generic overload's constraint; else E2532 (a Byte, a subrange, a Cardinal, a typed constant of Byte or an
  Int64 to an Integer, an integer constant beyond it, a real constant or an integer to a Double, an AnsiString, a short
  string or an AnsiChar to a string, an object to a Pointer, nil to a class, an interface, a class reference or a string,
  an integer to a Variant), System.SyncObjs' TInterlocked.CompareExchange too, which compiles with its type argument
  written. }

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
  TOver.Ov(I, B);
  TOver.Ov(I, R);
  TOver.Ov(I, R4);
  TOver.Ov(I, SI);
  TOver.Ov(I, W);
  TOver.Ov(I, C);
  TOver.Ov(I, L);
  TOver.Ov(R, I);
  TOver.Ov(B, 5);
  TOver.Ov(5, B);
  TOver.Ov(I, CB);
  TOver.Ov(I, 5000000000);
  TOver.Ov(I, nil);
  TOver.Ov(5, I);
  TOver.Ov(5, 300);
  TOver.Ov(I, -1);
  TOver.Ov(I, Byte(5));
  TOver.Ov(I, KB);
  TOver.Ov(I, Ord('a'));
  TOver.Ov(I, Cnt);
  TOver.Ov(I, I2);
  TOver.Ov(B, B);
  TOver.Ov3(I, B);
  TOver.Ov3(O, Bar);
  TOver.Ov4(I, B);
  TOver.Ov5(I, B);
  TOver.OvL([1, 300]);
  TOver.OvS(S, 'a');
  TOver.OvS(S, Ch);
  TOver.OvS(S, PC);
  TOver.OvS(S, WS);
  TOver.OvS(S, CA);
  TOver.OvS(S, AS1);
  TOver.OvS(S, SS);
  TOver.OvS(S, AC);
  TOver.OvS(S, nil);
  TOver.OvC(Ch, AC);
  TOver.OvO(O, Bar);
  TOver.OvO(O, nil);
  TOver.OvT(Obj, Bar);
  TOver.OvT(Obj, nil);
  TOver.OvF(IF1, IB);
  TOver.OvF(IF1, Impl);
  TOver.OvF(IF1, nil);
  TOver.OvP(P, PI);
  TOver.OvP(P, PC);
  TOver.OvP(P, O);
  TOver.OvPI(PI, nil);
  TOver.OvPI(PI, @I);
  TOver.OvD(D, 1.5);
  TOver.OvD(D, 2);
  TOver.OvD(D, I);
  TOver.OvD(D, Sg);
  TOver.OvE(E, D);
  TOver.OvB(Bo, BB);
  TOver.OvV(V, I);
  TOver.OvK(TC, FC);
  TOver.OvK(TC, nil);
  TOver.OvR(I, B);
  TOver.OvR(I, 5);
  if TInterlocked.CompareExchange(Obj, L1, nil) <> nil then L1.Free;
  TInterlocked.CompareExchange(L1, L2, nil);
  TInterlocked.CompareExchange(O, L1, nil);
  TInterlocked.CompareExchange<TList>(L1, L2, nil);
  TInterlocked.CompareExchange(Obj, O, O);
  TInterlocked.CompareExchange(I, 7, 5);
  TInterlocked.CompareExchange(I, B, 5);
  TInterlocked.Exchange(Obj, L1);
end.
