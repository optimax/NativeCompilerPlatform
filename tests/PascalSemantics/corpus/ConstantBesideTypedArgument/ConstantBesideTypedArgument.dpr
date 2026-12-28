program ConstantBesideTypedArgument;
{ An integer constant or nil given to a generic routine's type parameter beside another argument that gives the parameter a
  type of its own, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2532 for a Constant Beside a Typed Argument of One
  Type Parameter"): E2532 at the call where the two types differ, either way round, the other argument a variable, a typed
  constant, MaxInt, a typecast, SizeOf's value or an untyped constant's, given to a value, a const or a var parameter or as
  an open array's element; none where they are one type (a Byte and 200, a ShortInt and -1, a Pointer and nil, an Int64
  and 5000000000, a Cardinal and 3000000000, a NativeInt and 5000000000, an Integer typecast and an Integer). }

{$APPTYPE CONSOLE}

type
  TUtil = class
    class procedure Two<T>(X, Y: T);
    class procedure TwoC<T>(const X, Y: T);
    class procedure VarTwo<T>(var X: T; Y: T);
    class procedure ElemTwo<T>(const A: array of T; Y: T);
    class procedure Three<T>(X, Y, Z: T);
    class procedure Pair<T, U>(X: T; Y: U; Z: T);
  end;
  TFoo = class end;
  TBar = class(TFoo) end;
  TR = 0..127;
  TB = Byte;

class procedure TUtil.Two<T>(X, Y: T); begin end;
class procedure TUtil.TwoC<T>(const X, Y: T); begin end;
class procedure TUtil.VarTwo<T>(var X: T; Y: T); begin end;
class procedure TUtil.ElemTwo<T>(const A: array of T; Y: T); begin end;
class procedure TUtil.Three<T>(X, Y, Z: T); begin end;
class procedure TUtil.Pair<T, U>(X: T; Y: U; Z: T); begin end;

const
  CT: Integer = 5;
  CU = 5;

var
  I: Integer; B: Byte; SI: ShortInt; W: Word; C: Cardinal; L: Int64; NI: NativeInt;
  O: TFoo; P: Pointer; PI: PInteger; Q: ^Integer; S: string; R: TR; RB: TB;
  IA: array of Integer;
  E: (eA, eB);

begin
  TUtil.Two(5, I);
  TUtil.Two(I, 5);
  TUtil.Two(B, 5);
  TUtil.Two(5, B);
  TUtil.Two(W, 300);
  TUtil.Two(I, -5);
  TUtil.Two(O, nil);
  TUtil.Two(nil, O);
  TUtil.Two(PI, nil);
  TUtil.Two(Q, nil);
  TUtil.Two(S, nil);
  TUtil.Two(R, 5);
  TUtil.Two(E, 0);
  TUtil.TwoC(5, I);
  TUtil.VarTwo(I, 5);
  TUtil.VarTwo(O, nil);
  TUtil.ElemTwo(IA, 5);
  TUtil.ElemTwo([I], 5);
  TUtil.Three(5, I, 6);
  TUtil.Three(I, 5, 300);
  TUtil.Pair(5, I, I);
  TUtil.Pair(I, 5, 5);
  TUtil.Two(CT, 5);
  TUtil.Two(MaxInt, 5);
  TUtil.Two(Byte(5), 5);
  TUtil.Two(CU, I);
  TUtil.Two(SizeOf(I), I);
  TUtil.Two(I, SizeOf(I));
  TUtil.Two(B, 200);
  TUtil.Two(SI, -1);
  TUtil.Two(I, -40000);
  TUtil.Two(P, nil);
  TUtil.Two(nil, P);
  TUtil.Two(@I, nil);
  TUtil.Two(RB, 200);
  TUtil.Two(L, 5000000000);
  TUtil.Two(C, 3000000000);
  TUtil.Two(NI, 5000000000);
  TUtil.Two(Integer(5), I);
  TUtil.ElemTwo([5], 6);
end.
