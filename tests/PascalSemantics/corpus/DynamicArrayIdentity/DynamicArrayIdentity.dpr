program DynamicArrayIdentity;
{ Which dynamic array types dcc64 37.0 takes as one, in an assignment, a var parameter and Insert alike (TO-DO-PAS "Native
  Pascal: A System Routine's Arguments Checked Past One in Error", its neighbours): a generic type's (TArray<Integer>,
  TMy<Integer>, an alias of one) and an anonymous one or another generic type's, of the same element type; a declared one
  (TInts) is only itself, and two anonymous ones declared apart are not one (E2008, their names the same), two declared
  together are. Insert takes into a dynamic array an element, an array of its type or a bracketed list of elements (E2010
  naming a list 'Literal list'). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TMy<T> = array of T;
  TInts = array of Integer;
  TInts2 = TArray<Integer>;
  TBytes2 = array of Byte;
  TStrs = array of string;

var
  G: TArray<Integer>;
  M: TMy<Integer>;
  D: array of Integer;
  F: array of Integer;
  A, B: array of Integer;
  T: TInts;
  T2: TInts2;
  GB: TArray<Byte>;
  DS: array of string;
  FS: array of string;
  GS: TArray<string>;
  Bs: TBytes2;
  S: TStrs;
  St: string;

procedure TakeG(const X: TArray<Integer>); begin end;
procedure TakeVarG(var X: TArray<Integer>); begin end;
procedure TakeVarM(var X: TMy<Integer>); begin end;
procedure TakeT(const X: TInts); begin end;

procedure Assignments;
begin
  D := G;
  G := D;
  M := D;
  D := M;
  M := G;
  G := M;
  G := T2;
  A := B;
  DS := GS;
  GS := DS;
  D := F;
  DS := FS;
  G := T;
  T := G;
  D := T;
  GB := D;
end;

procedure Parameters;
begin
  TakeG(D);
  TakeVarG(D);
  TakeVarG(M);
  TakeVarM(G);
  TakeT(D);
end;

procedure Inserts;
begin
  Insert(G, D, 0);
  Insert(D, G, 0);
  Insert(M, G, 0);
  Insert(T2, G, 0);
  Insert(A, B, 0);
  Insert([7, 8], T, 0);
  Insert([], T, 0);
  Insert(['x', 'y'], S, 0);
  Insert(St, S, 0);
  Insert(F, D, 0);
  Insert(T, G, 0);
  Insert(G, T, 0);
  Insert(T, D, 0);
  Insert(Bs, T, 0);
  Insert(['a'], T, 0);
  Insert([1], S, 0);
  Insert(S, T, 0);
  Insert('a', T, 0);
  Insert(St, T, 0);
end;

begin
end.
