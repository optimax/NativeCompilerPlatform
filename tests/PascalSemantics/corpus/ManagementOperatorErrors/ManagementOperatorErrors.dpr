program ManagementOperatorErrors;
{ A record's class operators Assign, Initialize and Finalize declared with parameters dcc64 37.0 does not take (TO-DO-PAS
  "Native Pascal: E2618 for an Assign Operator's Plain const Parameter, as dcc64"; the Language Reference's section 16, item
  244 removed): one error at the heading's semicolon, before its directives, none at the implementation; Assign's second
  parameter a plain const, a value, an out, an untyped const, a const [Unsafe] one or one of another type E2618, in a generic
  record too; its first not a var one of the record's type E2617, before the second's; other than two parameters E2616,
  before either; Initialize's parameter not an out one E2644 and Finalize's not a var one E2645, more than one E2640 or
  E2641; a result E2025 alone, at the declaration's and at the implementation's semicolon; never E2518. A var one, a
  const [Ref] one, [Ref] const, const [System.Ref] and const [RefAttribute] are taken. Written for these checks; the lines
  are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TPlain = record
    V: Integer;
    class operator Assign(var Dest: TPlain; const Src: TPlain)
      ;
  end;

  TValue = record
    V: Integer;
    class operator Assign(var Dest: TValue;
      Src: TValue)
      ;
  end;

  TOut = record
    V: Integer;
    class operator Assign(var Dest: TOut; out Src: TOut);
  end;

  TUntyped = record
    V: Integer;
    class operator Assign(var Dest: TUntyped; const Src);
  end;

  TUnsafe = record
    V: Integer;
    class operator Assign(var Dest: TUnsafe; const [Unsafe] Src: TUnsafe);
  end;

  TOther = record
    V: Integer;
    class operator Assign(var Dest: TOther; const [ref] Src: Integer);
  end;

  TInlined = record
    V: Integer;
    class operator Assign(var Dest: TInlined; const Src: TInlined)
      ;
      inline;
  end;

  TGen<T> = record
    V: T;
    class operator Assign(var Dest: TGen<T>; const Src: TGen<T>);
  end;

  TConstTarget = record
    V: Integer;
    class operator Assign(const Dest: TConstTarget;
      const Src: TConstTarget)
      ;
  end;

  TValues = record
    V: Integer;
    class operator Assign(Dest: TValues; Src: TValues);
  end;

  TIntegers = record
    V: Integer;
    class operator Assign(var Dest: Integer; const Src: Integer);
  end;

  TOne = record
    V: Integer;
    class operator Assign(var Dest: TOne)
      ;
  end;

  TThree = record
    V: Integer;
    class operator Assign(Dest: TThree; const Src: TThree; X: Integer);
  end;

  TResult = record
    V: Integer;
    class operator Assign(var Dest: TResult; const Src: TResult)
      :
      Integer
      ;
  end;

  TTaken = record
    V: Integer;
    class operator Assign(var Dest: TTaken; const [ref] Src: TTaken);
  end;

  TTakenVar = record
    V: Integer;
    class operator Assign(var Dest, Src: TTakenVar);
  end;

  TTakenBefore = record
    V: Integer;
    class operator Assign(var Dest: TTakenBefore; [ref] const Src: TTakenBefore);
  end;

  TTakenQualified = record
    V: Integer;
    class operator Assign(var Dest: TTakenQualified; const [System.Ref] Src: TTakenQualified);
  end;

  TTakenAttribute = record
    V: Integer;
    class operator Assign(var Dest: TTakenAttribute; const [RefAttribute] Src: TTakenAttribute);
  end;

  TInitConst = record
    V: Integer;
    class operator Initialize(const Dest: TInitConst);
  end;

  TInitVar = record
    V: Integer;
    class operator Initialize(var Dest: TInitVar);
  end;

  TInitUntyped = record
    V: Integer;
    class operator Initialize(out Dest);
  end;

  TInitInteger = record
    V: Integer;
    class operator Initialize(out Dest: Integer);
  end;

  TInitTwo = record
    V: Integer;
    class operator Initialize(const Dest: TInitTwo; X: Integer);
  end;

  TInitResult = record
    V: Integer;
    class operator Initialize(const Dest: TInitResult)
      :
      Integer
      ;
  end;

  TFinValue = record
    V: Integer;
    class operator Finalize(Dest: TFinValue);
  end;

  TFinOut = record
    V: Integer;
    class operator Finalize(out Dest: TFinOut);
  end;

  TFinRef = record
    V: Integer;
    class operator Finalize(const [ref] Dest: TFinRef);
  end;

  TFinTwo = record
    V: Integer;
    class operator Finalize(var Dest: TFinTwo; var X: TFinTwo);
  end;

  TFinResult = record
    V: Integer;
    class operator Finalize(var Dest: TFinResult): Integer;
  end;

  TManaged = record
    V: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [ref] Src: TManaged);
  end;

class operator TPlain.Assign(var Dest: TPlain; const Src: TPlain);
begin
  Dest.V := Src.V;
end;

class operator TValue.Assign(var Dest: TValue; Src: TValue);
begin
  Dest.V := Src.V;
end;

class operator TOut.Assign(var Dest: TOut; out Src: TOut);
begin
  Dest.V := 0;
end;

class operator TUntyped.Assign(var Dest: TUntyped; const Src);
begin
  Dest.V := 0;
end;

class operator TUnsafe.Assign(var Dest: TUnsafe; const [Unsafe] Src: TUnsafe);
begin
  Dest.V := Src.V;
end;

class operator TOther.Assign(var Dest: TOther; const [ref] Src: Integer);
begin
  Dest.V := Src;
end;

class operator TInlined.Assign(var Dest: TInlined; const Src: TInlined);
begin
  Dest.V := Src.V;
end;

class operator TGen<T>.Assign(var Dest: TGen<T>; const Src: TGen<T>);
begin
  Dest.V := Src.V;
end;

class operator TConstTarget.Assign(const Dest: TConstTarget; const Src: TConstTarget);
begin
end;

class operator TValues.Assign(Dest: TValues; Src: TValues);
begin
end;

class operator TIntegers.Assign(var Dest: Integer; const Src: Integer);
begin
  Dest := Src;
end;

class operator TOne.Assign(var Dest: TOne);
begin
end;

class operator TThree.Assign(Dest: TThree; const Src: TThree; X: Integer);
begin
end;

class operator TResult.Assign(var Dest: TResult; const Src: TResult)
  :
  Integer
  ;
begin
  Result := 0;
end;

class operator TTaken.Assign(var Dest: TTaken; const [ref] Src: TTaken);
begin
  Dest.V := Src.V;
end;

class operator TTakenVar.Assign(var Dest, Src: TTakenVar);
begin
  Dest.V := Src.V;
end;

class operator TTakenBefore.Assign(var Dest: TTakenBefore; [ref] const Src: TTakenBefore);
begin
  Dest.V := Src.V;
end;

class operator TTakenQualified.Assign(var Dest: TTakenQualified; const [System.Ref] Src: TTakenQualified);
begin
  Dest.V := Src.V;
end;

class operator TTakenAttribute.Assign(var Dest: TTakenAttribute; const [RefAttribute] Src: TTakenAttribute);
begin
  Dest.V := Src.V;
end;

class operator TInitConst.Initialize(const Dest: TInitConst);
begin
end;

class operator TInitVar.Initialize(var Dest: TInitVar);
begin
  Dest.V := 0;
end;

class operator TInitUntyped.Initialize(out Dest);
begin
end;

class operator TInitInteger.Initialize(out Dest: Integer);
begin
  Dest := 0;
end;

class operator TInitTwo.Initialize(const Dest: TInitTwo; X: Integer);
begin
end;

class operator TInitResult.Initialize(const Dest: TInitResult)
  :
  Integer
  ;
begin
  Result := 0;
end;

class operator TFinValue.Finalize(Dest: TFinValue);
begin
end;

class operator TFinOut.Finalize(out Dest: TFinOut);
begin
  Dest.V := 0;
end;

class operator TFinRef.Finalize(const [ref] Dest: TFinRef);
begin
end;

class operator TFinTwo.Finalize(var Dest: TFinTwo; var X: TFinTwo);
begin
end;

class operator TFinResult.Finalize(var Dest: TFinResult): Integer;
begin
  Result := 0;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.V := 0;
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
end;

class operator TManaged.Assign(var Dest: TManaged; const [ref] Src: TManaged);
begin
  Dest.V := Src.V;
end;

var
  P1, P2: TPlain;
  M1, M2: TManaged;
begin
  P1.V := 1;
  P2 := P1;
  M1.V := 2;
  M2 := M1;
  WriteLn(P2.V, M2.V);
end.
