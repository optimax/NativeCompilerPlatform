program OverloadAfterConvention;
{ overload after a calling convention in a class's, a record's, an object type's and a helper's method (TO-DO-PAS "Native
  Pascal: overload After a Calling Convention in a Class or Record Read as dcc64 Reads It"), on dcc64 37.0's lines and
  with its codes: dcc64 does not take it there, a calling convention's rank being above overload's (TO-DO-PAS "Native
  Pascal: Class Method Directives Taken Only in dcc64's Order"), and reads it as a field's name (E2169, E2599 in a
  helper), the method declared without it, so that a second method of its name is E2267 at its name, and the method
  itself, after a first one marked overload, E2254. Before the calling convention it is taken, as outside types after
  it. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TC = class
    procedure M(X: Integer); stdcall; overload;
    A: Integer;
  public
    procedure M(X: string); overload;
    procedure N(X: Integer); overload; stdcall;
    procedure N(X: string); overload; cdecl;
  end;

  TR = record
    procedure M(X: Integer); cdecl; overload;
    B: Integer;
  public
    procedure M(X: string); overload;
    procedure N(X: Integer); overload; cdecl;
    procedure N(X: string); overload; pascal;
  end;

  TObj = object
    procedure M(X: Integer); safecall; overload;
    C: Integer;
  public
    procedure M(X: string); overload;
  end;

  THelper = class helper for TC
    procedure H(X: Integer); register; overload;
    procedure H(X: string); overload;
  end;

  TOnly = class
    procedure M(X: Integer); winapi; overload;
    D: Integer;
  end;

  TSecond = class
    procedure M(X: Integer); overload;
    procedure M(X: string); stdcall; overload;
    E: Integer;
  end;

procedure TC.M(X: Integer); begin end;
procedure TC.M(X: string); begin end;
procedure TC.N(X: Integer); begin end;
procedure TC.N(X: string); begin end;
procedure TR.M(X: Integer); begin end;
procedure TR.M(X: string); begin end;
procedure TR.N(X: Integer); begin end;
procedure TR.N(X: string); begin end;
procedure TObj.M(X: Integer); begin end;
procedure TObj.M(X: string); begin end;
procedure THelper.H(X: Integer); begin end;
procedure THelper.H(X: string); begin end;
procedure TOnly.M(X: Integer); begin end;
procedure TSecond.M(X: Integer); begin end;
procedure TSecond.M(X: string); begin end;

procedure P(X: Integer); stdcall; overload; begin end;
procedure P(X: string); stdcall; overload; begin end;

begin
end.
