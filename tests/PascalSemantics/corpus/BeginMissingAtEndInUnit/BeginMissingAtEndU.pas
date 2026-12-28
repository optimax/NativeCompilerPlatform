unit BeginMissingAtEndU;

// BeginMissingAtEndInUnit's unit: two routines whose blocks their declarations end at end. Written for these checks.

interface

procedure B;
procedure C;

implementation

procedure B;
end;

procedure C;
var
  K: Integer;
end;

end.
