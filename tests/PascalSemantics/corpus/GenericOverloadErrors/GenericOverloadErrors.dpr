program GenericOverloadErrors;
{ A generic method beside overloads that are not generic, called without type arguments, as dcc64 37.0 chooses (TO-DO-PAS
  "Native Pascal: The Run-Time Library's Overloads the VCL Calls"), its diagnostics on dcc64's lines: the type arguments
  the arguments give that break the generic method's class constraint leave it out, so that an Integer, a Double and a
  Pointer call their own overloads and a string none (E2250); of a tie, the overload that is not generic is called (a
  TObject), as TInterlocked.CompareExchange's are; type arguments given explicitly that break the constraint (E2511), or
  that the arguments do not fit (E2250). Written for these checks. }

uses
  System.Classes, System.SyncObjs;

type
  TNode = class
  end;

  TAtom = class
    class function Swap(var Target: Integer; Value: Integer): Integer; overload; static;
    class function Swap(var Target: Double; Value: Double): Double; overload; static;
    class function Swap(var Target: Pointer; Value: Pointer): Pointer; overload; static;
    class function Swap(var Target: TObject; Value: TObject): TObject; overload; static;
    class function Swap<T: class>(var Target: T; Value: T): T; overload; static;
    class function Kind(Value: Integer): Integer; overload; static;
    class function Kind<T: class>(Value: T): Integer; overload; static;
  end;

class function TAtom.Swap(var Target: Integer; Value: Integer): Integer;
begin
  Result := Target;
  Target := Value;
end;

class function TAtom.Swap(var Target: Double; Value: Double): Double;
begin
  Result := Target;
  Target := Value;
end;

class function TAtom.Swap(var Target: Pointer; Value: Pointer): Pointer;
begin
  Result := Target;
  Target := Value;
end;

class function TAtom.Swap(var Target: TObject; Value: TObject): TObject;
begin
  Result := Target;
  Target := Value;
end;

class function TAtom.Swap<T>(var Target: T; Value: T): T;
begin
  Result := Target;
  Target := Value;
end;

class function TAtom.Kind(Value: Integer): Integer;
begin
  Result := 1;
end;

class function TAtom.Kind<T>(Value: T): Integer;
begin
  Result := 2;
end;

var
  I: Integer;
  D: Double;
  P: Pointer;
  O: TObject;
  N: TNode;
  L, L2: TList;
  Ok: Boolean;
begin
  I := 0;
  D := 0;
  P := nil;
  O := nil;
  N := nil;
  L := nil;
  L2 := nil;
  I := TAtom.Swap(I, 1);
  D := TAtom.Swap(D, 1.5);
  P := TAtom.Swap(P, nil);
  O := TAtom.Swap(O, O);
  N := TAtom.Swap(N, N);
  I := TAtom.Kind(5);
  I := TAtom.Kind(O);
  I := TAtom.Kind('x');
  I := TInterlocked.CompareExchange(I, 7, 5);
  D := TInterlocked.CompareExchange(D, 2.5, 1.5);
  Ok := TInterlocked.CompareExchange(Ok, True, False);
  O := TInterlocked.CompareExchange(O, O, O);
  O := TInterlocked.CompareExchange(O, nil, nil);
  L := TInterlocked.CompareExchange<TList>(L, L2, nil);
  I := TInterlocked.CompareExchange<Integer>(I, 7, 5);
  L := TInterlocked.CompareExchange<TNode>(L, L2, nil);
end.
