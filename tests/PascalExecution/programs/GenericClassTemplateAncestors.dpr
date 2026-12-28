program GenericClassTemplateAncestors;
{ Generic classes derived from generic classes at their type parameters (TO-DO-PAS "Native Pascal: Generic Classes as
  Templates, Step 3: Interfaces"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 4), which npas
  lowers once as templates, each template's ancestor the ancestor's template class at the class's type parameters: a class
  derived from a box at its type parameter, overriding a virtual method and calling the inherited one, its inherited
  constructor, methods and fields; a class derived from it again; a class of two type parameters derived from the box at its
  second; a class that is not generic derived from such an instance; a class derived from a class implementing an interface,
  overriding the implementing method, and one listing the interface again; each at an Integer, a Double, a string and a
  record. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec = record
    A, B: Integer;
  end;

  IShow = interface
    ['{8B3D4A63-AE77-4E80-9F3B-2C3D4E5F6A71}']
    function Show: string;
  end;

  TBase<T> = class
  private
    FValue: T;
    FTag: string;
  public
    constructor Create(const AValue: T);
    destructor Destroy; override;
    function Get: T; virtual;
    function Size: Integer; virtual;
    procedure Put(const AValue: T);
    function Describe: string;
  end;

  TSub<T> = class(TBase<T>)
  private
    FCount: Integer;
  public
    constructor Create(const AValue: T; ACount: Integer);
    function Size: Integer; override;
    procedure Twice;
    function Count: Integer;
  end;

  TSubSub<T> = class(TSub<T>)
  public
    function Size: Integer; override;
  end;

  TPair<K, V> = class(TBase<V>)
  private
    FKey: K;
  public
    constructor Create(const AKey: K; const AValue: V);
    function Size: Integer; override;
    function Key: K;
  end;

  TIntSub = class(TSub<Integer>)
  public
    function Size: Integer; override;
  end;

  TShown<T> = class(TInterfacedObject, IShow)
  private
    FItem: T;
  public
    constructor Create(const AItem: T);
    function Show: string; virtual;
  end;

  TShownSub<T> = class(TShown<T>)
  public
    function Show: string; override;
  end;

  TShownAgain<T> = class(TShown<T>, IShow)
  public
    function Extra: Integer;
  end;

constructor TBase<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
  FTag := 'b';
end;

destructor TBase<T>.Destroy;
begin
  WriteLn('free ', ClassName, ' ', FTag);
  inherited;
end;

function TBase<T>.Get: T;
begin
  Result := FValue;
end;

function TBase<T>.Size: Integer;
begin
  Result := SizeOf(T);
end;

procedure TBase<T>.Put(const AValue: T);
begin
  FValue := AValue;
  FTag := FTag + 'p';
end;

function TBase<T>.Describe: string;
begin
  Result := ClassName + ' ' + IntToStr(Size);
end;

constructor TSub<T>.Create(const AValue: T; ACount: Integer);
begin
  inherited Create(AValue);
  FCount := ACount;
end;

function TSub<T>.Size: Integer;
begin
  Result := inherited Size + FCount;
end;

procedure TSub<T>.Twice;
begin
  Put(Get);
  FValue := Get;
  FTag := FTag + 't';
  Inc(FCount);
end;

function TSub<T>.Count: Integer;
begin
  Result := FCount;
end;

function TSubSub<T>.Size: Integer;
begin
  Result := inherited Size * 1000;
end;

constructor TPair<K, V>.Create(const AKey: K; const AValue: V);
begin
  inherited Create(AValue);
  FKey := AKey;
end;

function TPair<K, V>.Size: Integer;
begin
  Result := inherited Size + SizeOf(K) * 100;
end;

function TPair<K, V>.Key: K;
begin
  Result := FKey;
end;

function TIntSub.Size: Integer;
begin
  Result := inherited Size * 10;
end;

constructor TShown<T>.Create(const AItem: T);
begin
  inherited Create;
  FItem := AItem;
end;

function TShown<T>.Show: string;
begin
  Result := 'shown ' + ClassName + ' ' + IntToStr(SizeOf(FItem));
end;

function TShownSub<T>.Show: string;
begin
  Result := 'sub ' + inherited Show;
end;

function TShownAgain<T>.Extra: Integer;
begin
  Result := SizeOf(T) + 1;
end;

procedure Subs;
var
  S: TSub<string>;
  B: TBase<string>;
  D: TSub<Double>;
  R: TRec;
  X: TSub<TRec>;
  I: TIntSub;
  Z: TSubSub<Integer>;
begin
  S := TSub<string>.Create('a', 2);
  WriteLn(S.Describe, ' ', S.Get, ' ', S.Count);
  S.Twice;
  WriteLn(S.Size, ' ', S.Count, ' ', S.Get);
  B := S;
  WriteLn(B.Size, ' ', B is TSub<string>, ' ', B.Describe);
  B.Free;
  D := TSub<Double>.Create(2.5, 1);
  D.Twice;
  WriteLn(D.Describe, ' ', D.Get:0:1, ' ', D.Count);
  D.Free;
  R.A := 3;
  R.B := 4;
  X := TSub<TRec>.Create(R, 0);
  X.Twice;
  WriteLn(X.Describe, ' ', X.Get.A + X.Get.B);
  X.Free;
  I := TIntSub.Create(9, 5);
  I.Twice;
  WriteLn(I.Describe, ' ', I.Get, ' ', I.Count);
  I.Free;
  Z := TSubSub<Integer>.Create(1, 3);
  WriteLn(Z.Describe, ' ', Z is TSub<Integer>, ' ', Z.Count);
  Z.Free;
end;

procedure Pairs;
var
  P: TPair<Integer, string>;
  Q: TPair<string, Double>;
  B: TBase<Double>;
begin
  P := TPair<Integer, string>.Create(7, 'v');
  WriteLn(P.Describe, ' ', P.Key, ' ', P.Get);
  P.Free;
  Q := TPair<string, Double>.Create('k', 0.5);
  B := Q;
  WriteLn(B.Describe, ' ', Q.Key, ' ', B.Get:0:1);
  B.Free;
end;

procedure Shown;
var
  S: IShow;
  A: TShownAgain<string>;
begin
  S := TShownSub<Integer>.Create(1);
  WriteLn(S.Show);
  S := TShownSub<TRec>.Create(Default(TRec));
  WriteLn(S.Show);
  A := TShownAgain<string>.Create('x');
  S := A;
  WriteLn(S.Show, ' ', A.Extra);
  S := nil;
end;

begin
  try
    Subs;
    Pairs;
    Shown;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
TSub<System.string> 10 a 2
11 3 a
11 TRUE TSub<System.string> 11
free TSub<System.string> bpt
TSub<System.Double> 10 2.5 2
free TSub<System.Double> bpt
TSub<GenericClassTemplateAncestors.TRec> 9 7
free TSub<GenericClassTemplateAncestors.TRec> bpt
TIntSub 100 9 6
free TIntSub bpt
TSubSub<System.Integer> 7000 TRUE 3
free TSubSub<System.Integer> b
TPair<System.Integer,System.string> 408 7 v
free TPair<System.Integer,System.string> b
TPair<System.string,System.Double> 808 k 0.5
free TPair<System.string,System.Double> b
sub shown TShownSub<System.Integer> 4
sub shown TShownSub<GenericClassTemplateAncestors.TRec> 8
shown TShownAgain<System.string> 8 9
done
*)
