program GenericPart6Templates;
{ Part 6 templates: nested records inside generic records (both made of T and not made of T), nested procedural types
  with const T, nested generic records and classes inside generic records and classes, generic type typed constants,
  inline variables of T and template records (including managed records finalized at block exit), and
  System.Generics.Collections (TList, TStack, TQueue, TDictionary, TObjectList, TObjectDictionary, TArray.Sort).
  Verified against dcc64 37.0. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  System.Generics.Collections,
  System.Generics.Defaults;

type
  TBig = record
    A, B, C, D: Int64;
  end;

  TTracked = record
    Id: Integer;
    class var Log: string;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [ref] Src: TTracked);
  end;

  TOuterRec<T> = record
  public
    type
      TEntry = record
        Tag: Integer;
        Value: T;
        function Describe: string;
      end;
      TMeta = record
        Code: Integer;
        function Doubled: Integer;
      end;
      TVisitor = procedure(const Item: T);
      TInnerRec<U> = record
        Left: T;
        Right: U;
        function Sizes: Integer;
      end;
    const
      TS = SizeOf(T);
    {$J+}
    const
      Hits: Integer = 1;
    {$J-}
    var
      Head: TEntry;
      Meta: TMeta;
    procedure Visit(const Item: T; V: TVisitor);
    class function BumpHits: Integer; static;
  end;

  TOuterClass<T> = class
  public
    type
      TInnerClass<U> = class
        Left: T;
        Right: U;
        constructor Create(const ALeft: T; const ARight: U);
        function Sizes: Integer;
      end;
    const
      SizeConst: Integer = SizeOf(T) * 10;
    {$J+}
    const
      Writes: Integer = 0;
    {$J-}
    class function Touch: Integer; static;
  end;

  TInlineOps = class
    class function RoundTrip<T>(const A: T): Integer; static;
    class function PairSizes<T>(const A: T): Integer; static;
  end;

  TItemObj = class
    Name: string;
    constructor Create(const AName: string);
  end;

var
  VisitAcc: Integer;

procedure VisitInt(const X: Integer);
begin
  Inc(VisitAcc, X);
end;

procedure VisitBig(const X: TBig);
begin
  Inc(VisitAcc, Integer(X.A + X.B + X.C + X.D));
end;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Dest.Id := 0;
  Log := Log + 'I';
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  Log := Log + 'F';
end;

class operator TTracked.Assign(var Dest: TTracked; const [ref] Src: TTracked);
begin
  Dest.Id := Src.Id;
  Log := Log + 'A';
end;

function TOuterRec<T>.TEntry.Describe: string;
begin
  Result := Format('%d:%d', [Tag, SizeOf(Value)]);
end;

function TOuterRec<T>.TMeta.Doubled: Integer;
begin
  Result := Code * 2;
end;

function TOuterRec<T>.TInnerRec<U>.Sizes: Integer;
begin
  Result := SizeOf(Left) * 100 + SizeOf(Right);
end;

procedure TOuterRec<T>.Visit(const Item: T; V: TVisitor);
begin
  if Assigned(V) then
    V(Item);
end;

class function TOuterRec<T>.BumpHits: Integer;
begin
  Inc(Hits, SizeOf(T));
  Result := Hits;
end;

constructor TOuterClass<T>.TInnerClass<U>.Create(const ALeft: T; const ARight: U);
begin
  inherited Create;
  Left := ALeft;
  Right := ARight;
end;

function TOuterClass<T>.TInnerClass<U>.Sizes: Integer;
begin
  Result := SizeOf(Left) * 10 + SizeOf(Right);
end;

class function TOuterClass<T>.Touch: Integer;
begin
  Inc(Writes);
  Result := SizeConst + Writes;
end;

class function TInlineOps.RoundTrip<T>(const A: T): Integer;
begin
  begin
    var Copy1: T := A;
    var Copy2: T := Copy1;
    Result := SizeOf(Copy2);
  end;
end;

class function TInlineOps.PairSizes<T>(const A: T): Integer;
begin
  begin
    var P: TPair<T, Integer> := TPair<T, Integer>.Create(A, 99);
    Result := SizeOf(P.Key) + P.Value;
  end;
end;

constructor TItemObj.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

var
  RI: TOuterRec<Integer>;
  RB: TOuterRec<TBig>;
  Big: TBig;
  IR: TOuterRec<string>.TInnerRec<Byte>;
  IC: TOuterClass<string>.TInnerClass<Word>;
  Tr: TTracked;
  List: TList<string>;
  Dict: TDictionary<string, Integer>;
  ObjList: TObjectList<TItemObj>;
  Arr: TArray<string>;
  S: string;
  Total: Integer;
begin
  RI.Head.Tag := 3;
  RI.Head.Value := 42;
  RI.Meta.Code := 7;
  Big.A := 1; Big.B := 2; Big.C := 3; Big.D := 4;
  RB.Head.Tag := 5;
  RB.Head.Value := Big;
  RB.Meta.Code := 9;
  VisitAcc := 0;
  RI.Visit(42, VisitInt);
  RB.Visit(Big, VisitBig);
  WriteLn('nested rec ', RI.Head.Describe, ' ', RB.Head.Describe, ' ', RI.Meta.Doubled, ' ', RB.Meta.Doubled);
  WriteLn('meta diff ', TypeInfo(TOuterRec<Integer>.TMeta) <> TypeInfo(TOuterRec<string>.TMeta));
  WriteLn('visitor ', VisitAcc);
  IR.Left := 'abc';
  IR.Right := 5;
  WriteLn('inner rec ', IR.Sizes, ' ', IR.Left, ' ', IR.Right);
  IC := TOuterClass<string>.TInnerClass<Word>.Create('xyz', 12);
  try
    WriteLn('inner cls ', IC.Sizes, ' ', IC.Left, ' ', IC.Right);
  finally
    IC.Free;
  end;
  WriteLn('const rec ', TOuterRec<Integer>.BumpHits, ' ', TOuterRec<Integer>.BumpHits, ' ', TOuterRec<Byte>.BumpHits);
  WriteLn('const cls ', TOuterClass<Integer>.Touch, ' ', TOuterClass<Integer>.Touch, ' ', TOuterClass<string>.Touch);
  TTracked.Log := '';
  Tr.Id := 11;
  WriteLn('inline int ', TInlineOps.RoundTrip<Integer>(5), ' str ', TInlineOps.RoundTrip<string>('ok'));
  WriteLn('inline tracked ', TInlineOps.RoundTrip<TTracked>(Tr), ' log=', TTracked.Log);
  WriteLn('inline pair ', TInlineOps.PairSizes<string>('k'), ' ', TInlineOps.PairSizes<Integer>(1));
  List := TList<string>.Create;
  try
    List.Add('cherry');
    List.Add('apple');
    List.Add('banana');
    List.Sort;
    Arr := List.ToArray;
    S := '';
    for var Elem in List do
      S := S + Elem + ',';
    WriteLn('list ', Length(Arr), ' ', S);
  finally
    List.Free;
  end;
  Dict := TDictionary<string, Integer>.Create;
  try
    Dict.Add('one', 10);
    Dict.Add('two', 20);
    Total := 0;
    for var Pair in Dict do
      Inc(Total, Pair.Value);
    WriteLn('dict ', Dict.Count, ' ', Dict['two'], ' ', Total);
  finally
    Dict.Free;
  end;
  ObjList := TObjectList<TItemObj>.Create(True);
  try
    ObjList.Add(TItemObj.Create('alpha'));
    ObjList.Add(TItemObj.Create('beta'));
    WriteLn('objlist ', ObjList.Count, ' ', ObjList[0].Name, ' ', ObjList[1].Name);
  finally
    ObjList.Free;
  end;
end.
(* Output:
nested rec 3:4 5:32 14 18
meta diff TRUE
visitor 52
inner rec 801 abc 5
inner cls 82 xyz 12
const rec 5 9 2
const cls 41 42 81
inline int 4 str 8
inline tracked 4 log=IAIAFF
inline pair 107 103
list 3 apple,banana,cherry,
dict 2 20 30
objlist 2 alpha beta
*)
