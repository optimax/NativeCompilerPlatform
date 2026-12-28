program GenericSizeOfDefaultErrors;
{ A parameter's default of SizeOf of a type parameter in a generic's declaration: E2010 where the parameter's type does not
  take its Int64, E2026 where a method's implementation gives it again, E2037 where the implementation gives a constant in
  its place (TO-DO-PAS "Native Pascal: A Parameter's Default of SizeOf(T) in a Generic Type, as dcc64?"). Its diagnostics
  are dcc64's lines. }

type
  TBox<T> = class
    const RS = SizeOf(T);
    procedure Text(S: string = SizeOf(T));
    procedure Again(X: Integer = SizeOf(T));
    procedure Other(X: Integer = SizeOf(T));
    procedure Given(X: Integer = 5);
    procedure Named(B: Boolean = RS);
    procedure Kept(X: Integer = SizeOf(T) * 2);
  end;

procedure TBox<T>.Text(S: string);
begin
end;

procedure TBox<T>.Again(X: Integer = SizeOf(T));
begin
end;

procedure TBox<T>.Other(X: Integer = 4);
begin
end;

procedure TBox<T>.Given(X: Integer = SizeOf(T));
begin
end;

procedure TBox<T>.Named(B: Boolean);
begin
end;

procedure TBox<T>.Kept(X: Integer);
begin
end;

begin
end.
