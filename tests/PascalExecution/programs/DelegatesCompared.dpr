program DelegatesCompared;
{ Procedural values compared (TO-DO-PAS "Platform: Delegates Compared"), as dcc64 37.0 compiles them: after @, as it
  calls a procedural value beside an operator (P = Q is its E2015, M = N of procedures of parameters E2035; TO-DO-PAS
  "Native Pascal: Procedural Values Compared Without @ as dcc64 Refuses Them"). Two procedural variables holding one
  routine or two, @P = @Q, = and <>; a procedural variable and a routine named, on either side (@P = @Show,
  @Show = @P); a function's with @, and F = G comparing the results of both, called; method pointers of one method on
  one object, on two objects, of two methods, of a virtual method, compared by TMethod's = (routine and object), and
  one and a method named through its class (@M = @TCounter.Click), @M = @N comparing their code alone, as dcc64 does
  (@M = @N of A's and B's handlers true; @M = @A.Click is dcc64's E2036; TO-DO-PAS "Platform: A Delegate's Code"); a
  class method's; references to anonymous methods held or not (Assigned; dcc64's @X = @Y compares the variables'
  addresses); nil on either side and on both, and Assigned. }
type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TNotify = procedure(Sender: TObject) of object;
  TCounter = class
    procedure Click(Sender: TObject);
    procedure Other(Sender: TObject);
    procedure Changed(Sender: TObject); virtual;
    class procedure Shared(Sender: TObject);
  end;
  TAction = reference to procedure;

procedure TCounter.Click(Sender: TObject);
begin
end;

procedure TCounter.Other(Sender: TObject);
begin
end;

procedure TCounter.Changed(Sender: TObject);
begin
end;

class procedure TCounter.Shared(Sender: TObject);
begin
end;

procedure Show;
begin
end;

procedure Hide;
begin
end;

function One: Integer;
begin
  Result := 1;
end;

function Two: Integer;
begin
  Result := 1;
end;

function Made: TAction;
begin
  Result := procedure begin end;
end;

var
  P, Q: TProc0;
  F, G: TFunc0;
  M, N: TNotify;
  A, B: TCounter;
  X, Y: TAction;

begin
  P := Show;
  Q := Show;
  WriteLn(@P = @Q, ' ', @P <> @Q, ' ', @P = @Show, ' ', @Show = @P, ' ', @P = @Hide, ' ', @Hide <> @P, ' ', Assigned(P));
  Q := Hide;
  WriteLn(@P = @Q, ' ', @P <> @Q);

  F := One;
  G := Two;
  WriteLn(@F = @G, ' ', @F = @One, ' ', @Two = @G, ' ', F = G, ' ', F <> G);
  G := One;
  WriteLn(@F = @G);

  A := TCounter.Create;
  B := TCounter.Create;
  M := A.Click;
  N := A.Click;
  WriteLn(TMethod(M) = TMethod(N), ' ', @M = @N, ' ', @M = @TCounter.Click, ' ', @TCounter.Click = @M);
  N := B.Click;
  WriteLn(TMethod(M) = TMethod(N), ' ', TMethod(M) <> TMethod(N), ' ', @M = @N);
  N := A.Other;
  WriteLn(TMethod(M) = TMethod(N), ' ', @M = @N);
  M := A.Changed;
  N := A.Changed;
  WriteLn(TMethod(M) = TMethod(N));
  M := TCounter.Shared;
  N := TCounter.Shared;
  WriteLn(TMethod(M) = TMethod(N));

  X := procedure begin end;
  Y := X;
  WriteLn(Assigned(X), ' ', Assigned(Y));
  X := Made();
  Y := nil;
  WriteLn(Assigned(X), ' ', Assigned(Y));

  P := nil;
  WriteLn(@P = @Q, ' ', @Q = @P, ' ', @P = @Show, ' ', @P = nil, ' ', Assigned(P));
  Q := nil;
  WriteLn(@P = @Q, ' ', @P <> @Q);
  M := nil;
  WriteLn(TMethod(M) = TMethod(N), ' ', TMethod(N) = TMethod(M), ' ', Assigned(M), ' ', @M = nil);
  A.Free;
  B.Free;
end.

(* Output:
TRUE FALSE TRUE TRUE FALSE TRUE TRUE
FALSE TRUE
FALSE TRUE TRUE TRUE FALSE
TRUE
TRUE TRUE TRUE TRUE
FALSE TRUE TRUE
FALSE FALSE
TRUE
TRUE
TRUE TRUE
TRUE FALSE
FALSE FALSE FALSE TRUE FALSE
TRUE FALSE
FALSE FALSE FALSE TRUE
*)
