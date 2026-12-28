program NestedBesideGeneric;
{ A nested type named through its outer type where a generic type of the outer's name is declared beside it (TO-DO-PAS "Native
  Pascal: The Real Core's Declarations the View Leaves Out Silently", as the real core's ConfiguredTaskAwaitable and
  ConfiguredTaskAwaitable<TResult> are): G.Inner is the nested type of G, the type of no type parameters, in a method's result,
  its heading in the implementation, a variable's type and SizeOf, as dcc64 37.0 finds it; G<string>.Inner the generic type's. }
{$APPTYPE CONSOLE}

type
  G<T> = record
    type
      Inner = record Item: T; end;
  end;
  G = record
    type
      Inner = record X: Integer; end;
    function Get: G.Inner;
  end;

function G.Get: G.Inner;
begin
  Result.X := 5;
end;

var
  A: G;
  I: G.Inner;
  J: G<string>.Inner;
begin
  I := A.Get;
  J.Item := 'generic';
  WriteLn(I.X, ' ', J.Item, ' ', SizeOf(G.Inner), ' ', SizeOf(I));
end.

(* Output:
5 generic 4 4
*)
