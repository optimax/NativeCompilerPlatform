program GenericStaticArrayInstances;
{ Generic instances of anonymous static array types, as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Anonymous Static
  Arrays in Generic Instances, as dcc64's"): each call whose argument gives a type parameter an anonymous static array of
  elements that are not managed makes an instance of its own, the same variable's twice too, two variables declared together
  too, a record's field, a multi-dimensional array's row, an array of records, of characters, of Booleans' index, packed, a
  typed constant, an anonymous dynamic array's element given to an open array of T, a var parameter's, a value parameter's,
  of two type parameters either, a multi-dimensional one given to a var parameter; one call made again in a loop is one
  instance, and so is one call in a generic body, for each of the body's instances; a named static array is one instance; an
  anonymous static array of managed elements (strings, interfaces, variants, dynamic arrays, a managed record, references to
  a routine) is one instance for each such type, two declared together one; a value through an instance's result. }

{$APPTYPE CONSOLE}

type
  TRec = record A: Integer; end;
  TSRec = record S: string; end;
  TSA = array[0..1] of Integer;
  TProc = reference to procedure;

  TManaged = record
    A: Integer;
    class operator Initialize(out Dest: TManaged);
  end;

  TBox<T> = class
    class var Count: Integer;
  end;

  TPair<K, V> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Infer<T>(const X: T);
    class procedure Value<T>(X: T);
    class procedure Twice<T>(const X: T);
    class procedure Elem<T>(const A: array of T);
    class procedure Change<T>(var X: T);
    class procedure Pair<K, V>(const X: K; const Y: V);
    class function Same<T>(const A: T): T;
    class procedure Body<T>;
    class procedure Size<T>(const X: T);
  end;

  TGo<T> = class
    class procedure Go;
  end;

  THolder = record
    F: array[0..1] of Integer;
  end;

var
  SA: array[0..1] of Integer;
  SB: array[0..1] of Integer;
  SA1, SA2: array[0..1] of Integer;
  N: TSA;
  H: THolder;
  M2: array[0..1, 0..2] of Integer;
  MN: array[0..1] of array[0..2] of Integer;
  SR: array[0..1] of TRec;
  SE: array[Boolean] of Byte;
  SC: array[0..3] of Char;
  AA: array of array[0..1] of Integer;
  AM: array of array[0..1, 0..1] of Integer;
  PK: packed array[0..1] of Byte;
  SO: array[0..1] of TObject;
  SH: array[0..1] of ShortString;
  SL: array[0..1] of procedure;
  SS: array[0..1] of string;
  ST: array[0..1] of string;
  S3, S4: array[0..1] of string;
  SV: array[0..1] of Variant;
  SI: array[0..1] of IInterface;
  SM: array[0..1] of TSRec;
  SD: array[0..1] of TArray<Integer>;
  SN: array[0..1] of AnsiString;
  SG: array[0..1] of TManaged;
  SP: array[0..1] of TProc;
  MS: array[0..1, 0..1] of string;

const
  CA: array[0..1] of Integer = (1, 2);

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.A := 0;
end;

class procedure TUtil.Infer<T>(const X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Value<T>(X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Twice<T>(const X: T);
begin
  Infer(X);
  Infer(X);
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Change<T>(var X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Pair<K, V>(const X: K; const Y: V);
begin
  Inc(TPair<K, V>.Count);
  Write(' ', TPair<K, V>.Count);
end;

class function TUtil.Same<T>(const A: T): T;
begin
  Result := A;
end;

class procedure TUtil.Body<T>;
begin
  Infer(SA);
  Infer(SA);
end;

class procedure TUtil.Size<T>(const X: T);
begin
  Write(' ', SizeOf(T));
end;

class procedure TGo<T>.Go;
begin
  TUtil.Infer(SA);
end;

procedure Local;
begin
  TUtil.Infer(SA);
end;

var
  K: Integer;

begin
  SA[0] := 5; SA[1] := 6;
  Write('same:');
  TUtil.Infer(SA);
  TUtil.Infer(SA);
  WriteLn;
  Write('two:');
  TUtil.Infer(SB);
  TUtil.Infer(SB);
  WriteLn;
  Write('together:');
  TUtil.Infer(SA1);
  TUtil.Infer(SA2);
  TUtil.Infer(SA1);
  WriteLn;
  Write('named:');
  TUtil.Infer(N);
  TUtil.Infer(N);
  WriteLn;
  Write('field:');
  TUtil.Infer(H.F);
  TUtil.Infer(H.F);
  WriteLn;
  Write('rows:');
  TUtil.Infer(M2[0]);
  TUtil.Infer(M2[0]);
  TUtil.Infer(MN[1]);
  TUtil.Infer(MN[1]);
  WriteLn;
  Write('multi var:');
  TUtil.Change(M2);
  TUtil.Change(M2);
  TUtil.Change(MN);
  TUtil.Change(MN);
  WriteLn;
  Write('kinds:');
  TUtil.Infer(SR);
  TUtil.Infer(SR);
  TUtil.Infer(SE);
  TUtil.Infer(SE);
  TUtil.Infer(SC);
  TUtil.Infer(SC);
  TUtil.Infer(PK);
  TUtil.Infer(PK);
  TUtil.Infer(CA);
  TUtil.Infer(CA);
  TUtil.Infer(SO);
  TUtil.Infer(SO);
  TUtil.Infer(SH);
  TUtil.Infer(SH);
  TUtil.Infer(SL);
  TUtil.Infer(SL);
  WriteLn;
  Write('arrays:');
  SetLength(AA, 1);
  SetLength(AM, 1);
  TUtil.Infer(AA);
  TUtil.Infer(AA);
  TUtil.Elem(AA);
  TUtil.Elem(AA);
  TUtil.Infer(AA[0]);
  TUtil.Infer(AA[0]);
  TUtil.Elem(AM);
  TUtil.Elem(AM);
  WriteLn;
  Write('elem:');
  TUtil.Elem(SB);
  TUtil.Elem(SB);
  WriteLn;
  Write('var:');
  TUtil.Change(SA);
  TUtil.Change(SA);
  WriteLn;
  Write('value:');
  TUtil.Value(SR);
  TUtil.Value(SR);
  WriteLn;
  Write('pair:');
  TUtil.Pair(SA, 5);
  TUtil.Pair(SA, 5);
  TUtil.Pair(5, SA);
  TUtil.Pair(5, SA);
  WriteLn;
  Write('loop:');
  for K := 1 to 3 do TUtil.Infer(SA);
  WriteLn;
  Write('generic:');
  TGo<Integer>.Go;
  TGo<Integer>.Go;
  TGo<string>.Go;
  Local;
  Local;
  TUtil.Body<Integer>;
  TUtil.Body<Byte>;
  WriteLn;
  Write('twice:');
  TUtil.Twice(SA);
  TUtil.Twice(SA);
  WriteLn;
  Write('managed:');
  TUtil.Infer(SS);
  TUtil.Infer(SS);
  TUtil.Infer(ST);
  TUtil.Infer(ST);
  TUtil.Value(SS);
  TUtil.Change(SS);
  TUtil.Infer(S3);
  TUtil.Infer(S4);
  TUtil.Infer(SV);
  TUtil.Infer(SV);
  TUtil.Infer(SI);
  TUtil.Infer(SI);
  TUtil.Infer(SM);
  TUtil.Infer(SM);
  TUtil.Infer(SD);
  TUtil.Infer(SD);
  TUtil.Infer(SN);
  TUtil.Infer(SN);
  TUtil.Infer(SG);
  TUtil.Infer(SG);
  TUtil.Infer(SP);
  TUtil.Infer(SP);
  TUtil.Infer(MS);
  TUtil.Infer(MS);
  WriteLn;
  Write('size:');
  TUtil.Size(SA);
  TUtil.Size(SR);
  TUtil.Size(SC);
  TUtil.Size(PK);
  TUtil.Size(M2[1]);
  WriteLn;
  WriteLn('value: ', TUtil.Same(SA)[0], ' ', TUtil.Same(SA)[1], ' ', TUtil.Same(CA)[1], ' ', TUtil.Same(MN[0])[2]);
end.

(* Output:
same: 1 1
two: 1 1
together: 1 1 1
named: 1 2
field: 1 1
rows: 1 1 1 1
multi var: 1 1 1 1
kinds: 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1
arrays: 1 2 1 1 1 1 1 1
elem: 1 2
var: 1 1
value: 1 1
pair: 1 1 1 1
loop: 1 2 3
generic: 1 2 3 1 2 1 1 2 2
twice: 1 2 1 2
managed: 1 2 1 2 3 4 1 2 1 2 1 2 1 2 1 2 1 2 1 2 1 2 1 2
size: 8 8 8 2 12
value: 5 6 2 0
*)
