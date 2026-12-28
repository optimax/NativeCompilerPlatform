program DispinterfaceField;
{ A field of a dispinterface type, a class's and a record's, and a variable, as dcc64 37.0 compiles them (TO-DO-PAS "Native
  Pascal: A Dispinterface Field Lowered"): its reference is an IDispatch's, nil to start with, assigned and compared as
  an interface's, and released with its object or record. }

{$APPTYPE CONSOLE}

type
  IThing = dispinterface
    ['{6B29FC40-CA47-1067-B31D-00DD010662DA}']
    function Value: Integer; dispid 1;
    property Name: WideString dispid 2;
  end;

  THolder = class
  public
    Thing: IThing;
  end;

  TPair = record
    First, Second: IThing;
  end;

var
  H: THolder;
  R: TPair;
  N: IThing;
  D: IDispatch;

procedure Keep(var Pair: TPair; const Given: IThing);
begin
  Pair.Second := Given;
end;

begin
  H := THolder.Create;
  WriteLn(H.Thing = nil);
  H.Thing := N;
  WriteLn(Assigned(H.Thing));
  R.First := H.Thing;
  WriteLn(R.First = nil, ' ', R.First = R.Second);
  Keep(R, H.Thing);
  WriteLn(R.Second = nil);
  D := R.First;
  WriteLn(D = nil);
  H.Free;
  WriteLn('done');
end.
(* Output:
TRUE
FALSE
TRUE TRUE
TRUE
TRUE
done
*)
