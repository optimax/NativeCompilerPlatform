program InsertedListErrors;

{ Insert's source refused as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: Insert of One Array Into an Array of
  Arrays", its probes; Binder.Intrinsics.cs' InsertedList): into an array of arrays of Integer, a bracketed list neither
  of values the element type takes nor of values the element array's element type takes, a list of lists with a range
  among them too, 'Literal list'; a list with a range a set, 'Set', into an array of Integer too; nil where the element
  type takes no nil 'Pointer'; a string into an array of arrays of Char 'string'. A constant beyond the element's type
  W1012, in a list of the element array's elements too. }

type
  TGrid = TArray<TArray<Integer>>;

var
  N: TGrid;
  S: TArray<string>;
  Row: TArray<Integer>;
  A: TArray<Integer>;
  V: TArray<Variant>;
  CS: TArray<TArray<Char>>;
  NB: TArray<TArray<Byte>>;
  B: TArray<Byte>;

procedure Lists;
begin
  Insert(['a'], N, 0);
  Insert([[1], 'a'], N, 0);
  Insert([5, [6]], N, 0);
  Insert([[1], ['a']], N, 0);
  Insert([1.5], N, 0);
  Insert(S, N, 0);
  Insert([Row, 5], N, 0);
  Insert([5, Row], N, 0);
  Insert([[1..2]], N, 0);
end;

procedure Ranges;
begin
  Insert([1..2], N, 0);
  Insert([1..2], A, 0);
  Insert([1, 3..4], A, 0);
end;

procedure Others;
begin
  Insert(nil, A, 0);
  Insert(nil, V, 0);
  Insert('pq', CS, 0);
end;

procedure Constants;
begin
  Insert([[300]], NB, 0);
  Insert([[1], [2, 300]], NB, 0);
  Insert([300], NB, 0);
  Insert([300], B, 0);
end;

begin
  Lists;
  Ranges;
  Others;
  Constants;
end.
