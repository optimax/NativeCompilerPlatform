program Win64TypeNamesBeside;
{ System's NativeInt and NativeUInt named Int64 and UInt64 in an E2010 added beside those of Win64TypeNames (TO-DO-PAS
  "Native Pascal: NativeInt, NativeUInt and PChar Named as dcc64 Names Them"): an old-style object's virtual index, as
  dcc64 37.0 names them. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TA = object
    procedure V; virtual NativeInt(5);
    procedure W; virtual NativeUInt(5);
  end;

procedure TA.V;
begin
end;

procedure TA.W;
begin
end;

begin
end.
