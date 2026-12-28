program GenericConstructorValues;
{ T.Create in a generic body whose T, of the constructor constraint, is given a type that is no class, and given a class, as
  dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor Constraint Given
  Integer"): T's default value, no constructor run (0, '', nil, False, 0.0, an empty set, a zeroed static array, an empty
  dynamic array, an unassigned method pointer, an empty Variant), each assigned over a value; and of a class,
  the class's nearest Create of no parameters up its ancestry, a virtual one's override too (TBaz's Create(K) and TDef's
  Create(K: Integer = 9) passed over), of the constructor constraint alone, beside class and beside a class, in a generic
  type's method and in a generic method. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TMake<T: constructor> = class
    class function Make: T;
  end;

  TUtil = class
    class function Make<T: constructor>: T;
  end;

  TClassMake<T: class, constructor> = class
    class function Make: T;
  end;

  TFoo = class
    N: Integer;
    constructor Create;
  end;

  TFooMake<T: TFoo, constructor> = class
    class function Make: T;
  end;

  TBar = class(TFoo)
  end;

  TBaz = class(TFoo)
    constructor Create(K: Integer);
  end;

  TQux = class
    N: Integer;
    constructor Create; virtual;
  end;

  TQuux = class(TQux)
    constructor Create; override;
  end;

  TDef = class
    N: Integer;
    constructor Create(K: Integer = 9);
  end;

  TOver = class
    N: Integer;
    constructor Create; overload;
    constructor Create(K: Integer); overload;
  end;

  TNoCreate = class
    N: Integer;
  end;

  TP = ^Integer;
  TEnum = (eA, eB, eC);
  TSet = set of 0..31;
  TStatic = array[0..2] of Integer;
  TDyn = array of Integer;
  TMeth = procedure of object;

constructor TFoo.Create;
begin
  N := 1;
end;

constructor TBaz.Create(K: Integer);
begin
  N := K;
end;

constructor TQux.Create;
begin
  N := 3;
end;

constructor TQuux.Create;
begin
  N := 4;
end;

constructor TDef.Create(K: Integer);
begin
  N := K;
end;

constructor TOver.Create;
begin
  N := 5;
end;

constructor TOver.Create(K: Integer);
begin
  N := K;
end;

class function TMake<T>.Make: T;
begin
  Result := T.Create;
end;

class function TUtil.Make<T>: T;
begin
  Result := T.Create();
end;

class function TClassMake<T>.Make: T;
begin
  Result := T.Create;
end;

class function TFooMake<T>.Make: T;
begin
  Result := T.Create;
end;

procedure Values;
var
  I: Integer;
  S: string;
  A: AnsiString;
  SS: ShortString;
  P: Pointer;
  Q: TP;
  D: Double;
  E: TEnum;
  C: Char;
  B: Boolean;
  L: Int64;
  Cu: Currency;
  St: TSet;
  SA: TStatic;
  DA: TDyn;
  M: TMeth;
  V: Variant;
begin
  I := 7;
  I := TMake<Integer>.Make;
  WriteLn('Integer ', I);
  I := 7;
  I := TUtil.Make<Integer>;
  WriteLn('Integer ', I);
  S := 'x';
  S := TMake<string>.Make;
  WriteLn('string [', S, '] ', Length(S));
  A := 'ab';
  A := TMake<AnsiString>.Make;
  WriteLn('AnsiString ', Length(A));
  SS := 'ab';
  SS := TMake<ShortString>.Make;
  WriteLn('ShortString ', Length(SS));
  P := @I;
  P := TMake<Pointer>.Make;
  WriteLn('Pointer ', P = nil);
  Q := @I;
  Q := TMake<TP>.Make;
  WriteLn('TP ', Q = nil);
  D := 1.5;
  D := TMake<Double>.Make;
  WriteLn('Double ', D:0:2);
  E := eB;
  E := TMake<TEnum>.Make;
  WriteLn('TEnum ', Ord(E));
  C := 'z';
  C := TMake<Char>.Make;
  WriteLn('Char ', Ord(C));
  B := True;
  B := TMake<Boolean>.Make;
  WriteLn('Boolean ', B);
  L := 5;
  L := TMake<Int64>.Make;
  WriteLn('Int64 ', L);
  Cu := 1.5;
  Cu := TMake<Currency>.Make;
  WriteLn('Currency ', Cu:0:2);
  St := [1];
  St := TMake<TSet>.Make;
  WriteLn('TSet ', St = []);
  SA[0] := 1;
  SA[1] := 2;
  SA[2] := 3;
  SA := TMake<TStatic>.Make;
  WriteLn('TStatic ', SA[0], SA[1], SA[2]);
  DA := [1];
  DA := TMake<TDyn>.Make;
  WriteLn('TDyn ', Length(DA));
  M := nil;
  M := TMake<TMeth>.Make();
  WriteLn('TMeth ', Assigned(M));
  V := 5;
  V := TMake<Variant>.Make;
  WriteLn('Variant ', VarType(V));
end;

procedure Objects;
var
  N: TNoCreate;
  Q: TQuux;
begin
  WriteLn('A TFoo ', TMake<TFoo>.Make.N);
  WriteLn('A TBar ', TMake<TBar>.Make.N);
  WriteLn('A TBaz ', TMake<TBaz>.Make.N);
  WriteLn('A TQux ', TMake<TQux>.Make.N);
  WriteLn('A TQuux ', TMake<TQuux>.Make.N);
  WriteLn('A TDef ', TMake<TDef>.Make.N);
  WriteLn('A TOver ', TMake<TOver>.Make.N);
  Q := TUtil.Make<TQuux>();
  WriteLn('U TQuux ', Q.N);
  Q.Free;
  WriteLn('B TFoo ', TClassMake<TFoo>.Make.N);
  WriteLn('B TBaz ', TClassMake<TBaz>.Make.N);
  WriteLn('B TQuux ', TClassMake<TQuux>.Make.N);
  WriteLn('B TOver ', TClassMake<TOver>.Make.N);
  WriteLn('C TFoo ', TFooMake<TFoo>.Make.N);
  WriteLn('C TBar ', TFooMake<TBar>.Make.N);
  WriteLn('C TBaz ', TFooMake<TBaz>.Make.N);
  N := TMake<TNoCreate>.Make;
  WriteLn('TNoCreate ', N.N, ' ', N.ClassName);
  N.Free;
end;

begin
  Values;
  Objects;
end.

(* Output:
Integer 0
Integer 0
string [] 0
AnsiString 0
ShortString 0
Pointer TRUE
TP TRUE
Double 0.00
TEnum 0
Char 0
Boolean FALSE
Int64 0
Currency 0.00
TSet TRUE
TStatic 000
TDyn 0
TMeth FALSE
Variant 0
A TFoo 1
A TBar 1
A TBaz 1
A TQux 3
A TQuux 4
A TDef 0
A TOver 5
U TQuux 4
B TFoo 1
B TBaz 1
B TQuux 4
B TOver 5
C TFoo 1
C TBar 1
C TBaz 1
TNoCreate 0 TNoCreate
*)
