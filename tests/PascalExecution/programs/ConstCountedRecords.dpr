program ConstCountedRecords;
{ A record holding counted values and no managed record (a string alone, a string and an Integer, an interface alone, a dynamic
  array alone, two interfaces) given to a const parameter: the caller's variable, as dcc64 37.0 passes it, through a routine that
  is not generic, a generic routine's const T and System.Generics.Defaults' TComparison<T>, called directly and through a
  generic routine (ATLAS DevTools' review of the rule for a struct with value hooks, Documents/architecture/generics-v1-draft.md,
  section 12.10, item 9: the frontend names no value hook for such a record, so the platform's rule passes it by its size). At
  the records of 8 bytes in dcc64 (a string alone, a dynamic array alone), TComparison<T>'s parameter is a copy in npas, the
  platform's rule passing a struct of 8 bytes by value, where dcc64 passes the caller's variable (the Language Reference's
  section 16, item 343), so those print only their values; the generic routine's instance at them is the frontend's, which
  passes them as dcc64 does. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Defaults;

type
  TStr = record
    S: string;
  end;

  TStrInt = record
    S: string;
    N: Integer;
  end;

  TIntf = record
    I: IInterface;
  end;

  TDyn = record
    A: TArray<Integer>;
  end;

  TTwoIntf = record
    I, J: IInterface;
  end;

  TU = class
    class procedure Look<T>(const X: T; P: Pointer); static;
    class procedure Pick<T>(const A, B: T; const Cmp: TComparison<T>); static;
  end;

var
  Watched: Pointer;
  GS: TStr;
  GSI: TStrInt;
  GI: TIntf;
  GD: TDyn;
  G2: TTwoIntf;

procedure PlainS(const X: TStr; P: Pointer);
begin
  WriteLn('  plain ', Pointer(@X) = P);
end;

procedure PlainSI(const X: TStrInt; P: Pointer);
begin
  WriteLn('  plain ', Pointer(@X) = P);
end;

procedure PlainI(const X: TIntf; P: Pointer);
begin
  WriteLn('  plain ', Pointer(@X) = P);
end;

procedure PlainD(const X: TDyn; P: Pointer);
begin
  WriteLn('  plain ', Pointer(@X) = P);
end;

procedure Plain2(const X: TTwoIntf; P: Pointer);
begin
  WriteLn('  plain ', Pointer(@X) = P);
end;

class procedure TU.Look<T>(const X: T; P: Pointer);
begin
  WriteLn('  generic ', Pointer(@X) = P);
end;

class procedure TU.Pick<T>(const A, B: T; const Cmp: TComparison<T>);
var
  R: Integer;
begin
  R := Cmp(A, B);
  WriteLn('  picked ', R);
end;

function CompareS(const L, R: TStr): Integer;
begin
  WriteLn('  comparison ', L.S, R.S);
  Result := 1;
end;

function CompareSI(const L, R: TStrInt): Integer;
begin
  WriteLn('  comparison ', Pointer(@L) = Watched, ' ', L.S, L.N);
  Result := 2;
end;

function CompareI(const L, R: TIntf): Integer;
begin
  WriteLn('  comparison ', Pointer(@L) = Watched, ' ', L.I = nil);
  Result := 3;
end;

function CompareD(const L, R: TDyn): Integer;
begin
  WriteLn('  comparison ', Length(L.A), Length(R.A));
  Result := 4;
end;

function Compare2(const L, R: TTwoIntf): Integer;
begin
  WriteLn('  comparison ', Pointer(@L) = Watched, ' ', L.J = nil);
  Result := 5;
end;

procedure Run;
var
  CS: TComparison<TStr>;
  CSI: TComparison<TStrInt>;
  CI: TComparison<TIntf>;
  CD: TComparison<TDyn>;
  C2: TComparison<TTwoIntf>;
begin
  WriteLn('a string alone');
  PlainS(GS, @GS);
  TU.Look<TStr>(GS, @GS);
  CS := CompareS;
  CS(GS, GS);
  TU.Pick<TStr>(GS, GS, CompareS);

  WriteLn('a string and an Integer');
  PlainSI(GSI, @GSI);
  TU.Look<TStrInt>(GSI, @GSI);
  Watched := @GSI;
  CSI := CompareSI;
  CSI(GSI, GSI);
  TU.Pick<TStrInt>(GSI, GSI, CompareSI);

  WriteLn('an interface alone');
  PlainI(GI, @GI);
  TU.Look<TIntf>(GI, @GI);
  Watched := @GI;
  CI := CompareI;
  CI(GI, GI);
  TU.Pick<TIntf>(GI, GI, CompareI);

  WriteLn('a dynamic array alone');
  PlainD(GD, @GD);
  TU.Look<TDyn>(GD, @GD);
  CD := CompareD;
  CD(GD, GD);
  TU.Pick<TDyn>(GD, GD, CompareD);

  WriteLn('two interfaces');
  Plain2(G2, @G2);
  TU.Look<TTwoIntf>(G2, @G2);
  Watched := @G2;
  C2 := Compare2;
  C2(G2, G2);
  TU.Pick<TTwoIntf>(G2, G2, Compare2);
end;

begin
  GS.S := 'a';
  GSI.S := 'b';
  GSI.N := 7;
  GD.A := [1, 2];
  Run;
end.

(* Output:
a string alone
  plain TRUE
  generic TRUE
  comparison aa
  comparison aa
  picked 1
a string and an Integer
  plain TRUE
  generic TRUE
  comparison TRUE b7
  comparison TRUE b7
  picked 2
an interface alone
  plain TRUE
  generic TRUE
  comparison TRUE TRUE
  comparison TRUE TRUE
  picked 3
a dynamic array alone
  plain TRUE
  generic TRUE
  comparison 22
  comparison 22
  picked 4
two interfaces
  plain TRUE
  generic TRUE
  comparison TRUE TRUE
  comparison TRUE TRUE
  picked 5
*)
