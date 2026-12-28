program GenericInstanceParameters;

{ Arguments given to a generic routine's parameter of a generic type's instance of its type parameters, as dcc64 37.0
  reports them (TO-DO-PAS "Native Pascal: No Type Parameter Inferred From a Parameter of TArray<T> or TBox<T>, as dcc64"):
  such a parameter (TArray<T>, TBox<T>, TMy<T>, TRec<T>, TFunc<T>, TProc<T>, TBox<TArray<T>>, TArray<U>) gives its type
  parameter nothing, so that any argument there but nil is E2010 naming the parameter's type and the argument's, E2033
  naming them for a var or out parameter, also where another argument gives the type parameter, before E2532; a bracketed
  list there is E2010 naming T and its element's type; a type parameter no argument gives is E2531. An open array of T
  infers T from a dynamic array, a static array and a generic type's array. Among overloads, a generic routine so refused
  is left out (E2250 where no other takes the arguments), and E2531 is the call's. A type argument written is no error. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TBox<T> = class
    Value: T;
  end;
  TBar = class(TBox<Integer>)
  end;
  TMy<T> = array of T;
  TRec<T> = record
    Value: T;
  end;
  TUtil = class
    class procedure Arr<T>(const A: TArray<T>);
    class procedure ArrX<T>(const A: TArray<T>; X: T);
    class procedure XArr<T>(X: T; const A: TArray<T>);
    class procedure ArrS<T>(const A: TArray<T>; X: T; Y: T);
    class procedure Open<T>(const A: array of T);
    class procedure Box<T>(B: TBox<T>);
    class procedure BoxX<T>(B: TBox<T>; X: T);
    class procedure BoxArr<T>(B: TBox<TArray<T>>);
    class procedure My<T>(const A: TMy<T>);
    class procedure Rec<T>(const R: TRec<T>);
    class procedure Fn<T>(F: TFunc<T>);
    class procedure Pr<T>(P: TProc<T>);
    class procedure VarArr<T>(var A: TArray<T>);
    class procedure VarBox<T>(var B: TBox<T>);
    class procedure OutArr<T>(out A: TArray<T>);
    class procedure Make<T>(X: Integer);
    class procedure ArrInt<T>(const A: TArray<Integer>);
    class procedure Two<T, U>(X: T; const A: TArray<U>);
    class procedure Ov(X: Integer); overload;
    class procedure Ov<T>(const A: TArray<T>); overload;
    class procedure Ov2(const S: string); overload;
    class procedure Ov2<T>(const A: TArray<T>); overload;
    class procedure Ov2<T>(X: T; Y: T); overload;
    class procedure Ov3(const S: string); overload;
    class procedure Ov3<T>(X: Integer); overload;
    class procedure Ov4<T>(X: Integer); overload;
    class procedure Ov4<T>(X: T; Y: Integer); overload;
    class procedure Ov5(const S: string); overload;
    class procedure Ov5<T>(B: TBox<T>); overload;
    class procedure Ov6(const S: string); overload;
    class procedure Ov6<T>(B: TBox<T>; X: T); overload;
  end;

class procedure TUtil.Arr<T>(const A: TArray<T>); begin end;
class procedure TUtil.ArrX<T>(const A: TArray<T>; X: T); begin end;
class procedure TUtil.XArr<T>(X: T; const A: TArray<T>); begin end;
class procedure TUtil.ArrS<T>(const A: TArray<T>; X: T; Y: T); begin end;
class procedure TUtil.Open<T>(const A: array of T); begin end;
class procedure TUtil.Box<T>(B: TBox<T>); begin end;
class procedure TUtil.BoxX<T>(B: TBox<T>; X: T); begin end;
class procedure TUtil.BoxArr<T>(B: TBox<TArray<T>>); begin end;
class procedure TUtil.My<T>(const A: TMy<T>); begin end;
class procedure TUtil.Rec<T>(const R: TRec<T>); begin end;
class procedure TUtil.Fn<T>(F: TFunc<T>); begin end;
class procedure TUtil.Pr<T>(P: TProc<T>); begin end;
class procedure TUtil.VarArr<T>(var A: TArray<T>); begin end;
class procedure TUtil.VarBox<T>(var B: TBox<T>); begin end;
class procedure TUtil.OutArr<T>(out A: TArray<T>); begin end;
class procedure TUtil.Make<T>(X: Integer); begin end;
class procedure TUtil.ArrInt<T>(const A: TArray<Integer>); begin end;
class procedure TUtil.Two<T, U>(X: T; const A: TArray<U>); begin end;
class procedure TUtil.Ov(X: Integer); begin end;
class procedure TUtil.Ov<T>(const A: TArray<T>); begin end;
class procedure TUtil.Ov2(const S: string); begin end;
class procedure TUtil.Ov2<T>(const A: TArray<T>); begin end;
class procedure TUtil.Ov2<T>(X: T; Y: T); begin end;
class procedure TUtil.Ov3(const S: string); begin end;
class procedure TUtil.Ov3<T>(X: Integer); begin end;
class procedure TUtil.Ov4<T>(X: Integer); begin end;
class procedure TUtil.Ov4<T>(X: T; Y: Integer); begin end;
class procedure TUtil.Ov5(const S: string); begin end;
class procedure TUtil.Ov5<T>(B: TBox<T>); begin end;
class procedure TUtil.Ov6(const S: string); begin end;
class procedure TUtil.Ov6<T>(B: TBox<T>; X: T); begin end;

var
  I: Integer; S: string; BY: Byte;
  TIA: TArray<Integer>; IA: array of Integer; SA: array[0..1] of Integer; MY: TMy<Integer>; TSA: TArray<string>;
  B: TBox<Integer>; BA: TBox<TArray<Integer>>; R: TRec<Integer>; BR: TBar; FI: TFunc<Integer>; PI: TProc<Integer>;

begin
  TUtil.Arr(TIA);
  TUtil.Arr(IA);
  TUtil.Arr(MY);
  TUtil.Arr(TSA);
  TUtil.Arr(I);
  TUtil.Arr(S);
  TUtil.Arr([5, 6]);
  TUtil.Arr([]);
  TUtil.Arr(nil);
  TUtil.ArrX(TIA, I);
  TUtil.XArr(I, TIA);
  TUtil.ArrX(TIA, 5);
  TUtil.ArrX(TIA, 'a');
  TUtil.ArrS(TIA, I, 'a');
  TUtil.ArrS(TIA, I, BY);
  TUtil.XArr(I, nil);
  TUtil.ArrX(nil, I);
  TUtil.Open(TIA);
  TUtil.Open(IA);
  TUtil.Open(SA);
  TUtil.Open(MY);
  TUtil.Box(B);
  TUtil.Box(BR);
  TUtil.Box(5);
  TUtil.Box(nil);
  TUtil.BoxX(B, I);
  TUtil.BoxArr(BA);
  TUtil.My(MY);
  TUtil.My(TIA);
  TUtil.Rec(R);
  TUtil.Fn(FI);
  TUtil.Pr(PI);
  TUtil.VarArr(TIA);
  TUtil.VarBox(B);
  TUtil.OutArr(TIA);
  TUtil.Make(5);
  TUtil.ArrInt(TIA);
  TUtil.Two(I, TIA);
  TUtil.Two(I, nil);
  TUtil.Two(TIA, I);
  TUtil.Arr<Integer>(TIA);
  TUtil.Box<Integer>(B);
  TUtil.Ov(TIA);
  TUtil.Ov(I);
  TUtil.Ov2(TIA);
  TUtil.Ov2(I, I);
  TUtil.Ov3(5);
  TUtil.Ov4(5);
  TUtil.Ov5(B);
  TUtil.Ov5(nil);
  TUtil.Ov6(B, I);
  TUtil.Ov6(nil, I);
end.
