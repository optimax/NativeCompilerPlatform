program ForInVariantListErrors;

{ for-in over a bracketed list holding a Variant, an array of Variants, with a character for its variable, E2010 naming the
  character's type and 'Variant', as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: for-in Over a Bracketed List
  Holding a Variant", its probes); a range beside a Variant E2001. Written for these checks. }

{$APPTYPE CONSOLE}

var
  V: Variant;
  C: Char;
  A: AnsiChar;
  X: Integer;

begin
  V := 1;
  for C in [V] do Write(C);
  for A in [V, 'a'] do Write(A);
  for C in ['a', V] do Write(C);
  for X in [V..7] do Write(X);
end.
