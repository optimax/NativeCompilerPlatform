program GenericConstraintArguments;

{ Type arguments that break a generic routine's constraints, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2010
  for a Generic Routine Whose Inferred Type Arguments Break Its Constraints"): inferred, the call's only routine is E2010
  naming the type parameter and the argument's type (a class, record, constructor, class type and interface constraint;
  'array of T' and the array's type for an open array; T and the element's type for a bracketed list), the first such
  argument's, before E2532; nil breaks none (TObject to a class constraint, Pointer to the others); written, the
  constraint's own error (E2511, E2512, E2513, E2514, E2515). A constructor constraint refuses only a record and an
  interface (TBoxC<Integer>, of a string, a pointer, an enumeration, a set, an array, a procedural type, a Variant or a
  class reference, and a class without a constructor Create of no parameters, taken). Among overloads, an instance whose
  type arguments break its constraints is left out (E2250 where no other takes the arguments). }

{$APPTYPE CONSOLE}

type
  IFoo = interface end;
  TBase = class end;
  TFoo = class end;
  TImpl = class(TInterfacedObject, IFoo) end;
  TRec = record X: Integer end;
  TNoCtor = class
    constructor Create(X: Integer);
  end;
  TColor = (cRed, cGreen);
  TSet = set of TColor;
  TSA = array[0..1] of Integer;
  TProc = procedure;
  TClassRef = class of TFoo;
  TBoxC<T: constructor> = class end;
  TUtil = class
    class procedure Cls<T: class>(X: T);
    class procedure Rec<T: record>(X: T);
    class procedure Ctor<T: constructor>(X: T);
    class procedure Base<T: TBase>(X: T);
    class procedure Intf<T: IFoo>(X: T);
    class procedure Cls2<T: class>(X, Y: T);
    class function Fun<T: class>(X: T): T;
    class procedure ClsCtor<T: class, constructor>(X: T);
    class procedure Pair<T: class; U: record>(X: T; Y: U);
    class procedure ClsArr<T: class>(const A: array of T);
    class procedure OvA(X: string); overload;
    class procedure OvA<T>(const A: TArray<T>); overload;
    class procedure OvC(X: string); overload;
    class procedure OvC<T: class>(X: T); overload;
    class procedure Ov3(X, Y: Integer); overload;
    class procedure Ov3<T: class>(X, Y: T); overload;
  end;

constructor TNoCtor.Create(X: Integer); begin end;
class procedure TUtil.Cls<T>(X: T); begin end;
class procedure TUtil.Rec<T>(X: T); begin end;
class procedure TUtil.Ctor<T>(X: T); begin end;
class procedure TUtil.Base<T>(X: T); begin end;
class procedure TUtil.Intf<T>(X: T); begin end;
class procedure TUtil.Cls2<T>(X, Y: T); begin end;
class function TUtil.Fun<T>(X: T): T; begin Result := X end;
class procedure TUtil.ClsCtor<T>(X: T); begin end;
class procedure TUtil.Pair<T, U>(X: T; Y: U); begin end;
class procedure TUtil.ClsArr<T>(const A: array of T); begin end;
class procedure TUtil.OvA(X: string); begin end;
class procedure TUtil.OvA<T>(const A: TArray<T>); begin end;
class procedure TUtil.OvC(X: string); begin end;
class procedure TUtil.OvC<T>(X: T); begin end;
class procedure TUtil.Ov3(X, Y: Integer); begin end;
class procedure TUtil.Ov3<T>(X, Y: T); begin end;

var
  I: Integer; B: Byte; S: string; O: TFoo; Bs: TBase; R: TRec; Im: TImpl; IF1: IFoo; NC: TNoCtor;
  D: Double; IA: array of Integer; F: TFoo; TIA: TArray<Integer>;
  X1: TBoxC<Integer>;
  X2: TBoxC<TRec>;
  X3: TBoxC<string>;
  X4: TBoxC<Pointer>;
  X5: TBoxC<TColor>;
  X6: TBoxC<TSet>;
  X7: TBoxC<TSA>;
  X8: TBoxC<TArray<Integer>>;
  X9: TBoxC<TProc>;
  X10: TBoxC<Variant>;
  X11: TBoxC<TClassRef>;
  X12: TBoxC<IFoo>;
  X13: TBoxC<TFoo>;
  X14: TBoxC<Double>;
  X15: TBoxC<ShortString>;
  X16: TBoxC<TNoCtor>;

begin
  TUtil.Cls(5);
  TUtil.Cls(I);
  TUtil.Cls(R);
  TUtil.Cls(S);
  TUtil.Cls(nil);
  TUtil.Cls(IF1);
  TUtil.Cls(B);
  TUtil.Cls(D);
  TUtil.Cls(5 + I);
  TUtil.Cls('abc');
  TUtil.Cls<Integer>(I);
  TUtil.Rec(O);
  TUtil.Rec(S);
  TUtil.Rec(IF1);
  TUtil.Rec(IA);
  TUtil.Rec<TFoo>(O);
  TUtil.Ctor(I);
  TUtil.Ctor(O);
  TUtil.Ctor(NC);
  TUtil.Ctor(R);
  TUtil.Ctor(S);
  TUtil.Ctor(D);
  TUtil.Ctor(IF1);
  TUtil.Ctor<Integer>(I);
  TUtil.Ctor<string>(S);
  TUtil.Ctor<TRec>(R);
  TUtil.Base(O);
  TUtil.Base(I);
  TUtil.Base(Bs);
  TUtil.Base(nil);
  TUtil.Base<TFoo>(O);
  TUtil.Intf(O);
  TUtil.Intf(I);
  TUtil.Intf(Im);
  TUtil.Intf(nil);
  TUtil.Intf<TFoo>(O);
  TUtil.Cls2(5, 6);
  TUtil.Cls2(O, I);
  TUtil.Cls2(I, O);
  TUtil.Cls2(Bs, nil);
  F := TUtil.Fun(5);
  TUtil.ClsCtor(I);
  TUtil.ClsCtor(NC);
  TUtil.Pair(I, I);
  TUtil.Pair(O, O);
  TUtil.ClsArr([1, 2]);
  TUtil.ClsArr(IA);
  TUtil.OvA(TIA);
  TUtil.OvC(5);
  TUtil.OvC(O);
  TUtil.Ov3(O, I);
  TUtil.Ov3(I, O);
  TUtil.Ov3(I, I);
end.
