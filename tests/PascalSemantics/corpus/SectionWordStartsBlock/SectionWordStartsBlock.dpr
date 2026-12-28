program SectionWordStartsBlock;

{$APPTYPE CONSOLE}

// A routine's declarations that end at finalization or initialization, as dcc64 37.0 reads them: the word starts the
// routine's block, its begin missing ("Declaration expected but 'FINALIZATION' found", "'BEGIN' expected but
// 'INITIALIZATION' found"), its statements the block's, bound.

procedure Q;
var
  J: Integer;
finalization
  J := 'f';
  Q;
end;

procedure R;
var
  J: Integer;
initialization
  J := 'g';
end;

procedure S;
finalization
  S := 'h';
end;

var
  K: Integer;

begin
  K := 'z';
end.
