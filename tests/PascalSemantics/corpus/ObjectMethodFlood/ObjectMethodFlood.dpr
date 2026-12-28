program ObjectMethodFlood;
{ dcc64 37.0's flood control (an error at most 10 columns after the last one on its line left out) over an old-style
  object type's method declared again without virtual (TO-DO-PAS "Native Pascal: Object Type Declarations dcc64
  Refuses"): it reports E2037, an error of the method's symbol, at the start of the line of the method's name, so that
  after a field's error on that line E2037 is left out, however far from it the heading is, and the E2169 of override or
  far after it is given; ObjectMethodDirectives' procedure V; override; is E2037 and E2169. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = object
    procedure V; virtual;
    procedure W; virtual;
  end;

  TA = object(TBase)
    Y: Gone; procedure V; override;
    X1: Integer;
  end;

  TB = object(TBase)
    Z: Gone;procedure W(A: Byte); far;
    X2: Integer;
  end;

  TC = object(TBase)
    Q: Gone;                              procedure V;
  end;

procedure TBase.V;
begin
end;

procedure TBase.W;
begin
end;

procedure TA.V;
begin
end;

procedure TC.V;
begin
end;

procedure TB.W(A: Byte);
begin
end;

begin
end.
