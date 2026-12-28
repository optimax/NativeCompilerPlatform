program ConstructorLikeManagementOperators;
{ A record's class operators Initialize and Finalize, which dcc64 37.0 checks as a constructor and a destructor
  (TO-DO-PAS "Native Pascal: A Parameterless Initialize or Finalize as a Constructor or Destructor, as dcc64"; what is
  left the Language Reference's section 16, item 284): inline on one, with a parameter or without, E2442 at the
  directive, as on a constructor or a destructor; static on one E2376, then E2037 at its implementation's name, its
  body not a method's (E2003 for a field named bare), and E2065 for it, as static on a constructor; of two of them
  without a parameter (E2646 or E2647, then E2252), an implementation in the short form after the first one's the
  first one's again, E2004 'TTwice.&op_Initialize' at its body, E2065 for the second, as for a class's method declared
  twice. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TInline = record
    V: Integer;
    class operator Initialize; inline;
    class operator Finalize;
      inline;
  end;

  TInlineOut = record
    V: Integer;
    class operator Initialize(out Dest: TInlineOut); inline;
    class operator Finalize(var Dest: TInlineOut);
      inline;
  end;

  TStatic = record
    V: Integer;
    class operator Initialize; static;
    class operator Finalize;
      static;
  end;

  TStaticOut = record
    V: Integer;
    class operator Initialize(out Dest: TStaticOut);
      static;
  end;

  TTwice = record
    V: Integer;
    class operator Initialize;
    class operator Initialize;
    class operator Finalize;
    class operator Finalize;
  end;

  TShape = class
    constructor Create;
      static;
    destructor Done;
      inline;
    procedure Draw;
    procedure Draw;
  end;

class operator TInline.Initialize;
begin
  V := 1;
end;

class operator TInline.Finalize;
begin
end;

class operator TInlineOut.Initialize(out Dest: TInlineOut);
begin
  Dest.V := 1;
end;

class operator TInlineOut.Finalize(var Dest: TInlineOut);
begin
end;

class operator TStatic.Initialize;
begin
  V := 2;
end;

class operator TStatic.Finalize;
begin
end;

class operator TStaticOut.Initialize(out Dest: TStaticOut);
begin
  Dest.V := 2;
  V := 3;
end;

class operator TTwice.Initialize;
begin
  V := 1;
end;

class operator TTwice.Initialize;
begin
  V := 2;
end;

class operator TTwice.Finalize;
begin
end;

class operator TTwice.Finalize;
begin
end;

constructor TShape.Create;
begin
end;

destructor TShape.Done;
begin
end;

procedure TShape.Draw;
begin
end;

procedure TShape.Draw;
begin
end;

var
  J: Integer;
begin
  J := 'a';
end.
