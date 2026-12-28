program GlobalsReleased;
{ Globals released at the end (TO-DO-PAS "Native Pascal: Globals Released at the End"): after the main block, the
  interfaces held by the program's global variables, directly, in a record's field, in a dynamic array's and a static
  array's elements and in an anonymous method's captured variable, are released in the order the globals are declared,
  their objects destroyed, as Delphi releases them; then the unit's finalization section runs, and then its globals are
  released, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: Managed Global Records Finalized in Declaration Order"). An
  object whose global the program set to nil was destroyed then. }
uses
  GlobalsHeld;

type
  THolder = record
    Item: IInterface;
    Count: Integer;
  end;
  TLater = reference to procedure;

var
  Held: IInterface;
  Kept: THolder;
  Items: array of IInterface;
  Fixed: array[0..1] of IInterface;
  Later: TLater;
  Text: string;
  Released: IInterface;

procedure MakeLater;
var
  Captured: IInterface;
begin
  Captured := TTracked.Create('a captured variable''s');
  Later := procedure begin WriteLn('the anonymous method holds it: ', Captured <> nil) end;
end;

begin
  Held := TTracked.Create('a global''s');
  Kept.Item := TTracked.Create('a record''s field''s');
  Kept.Count := 1;
  SetLength(Items, 2);
  Items[0] := TTracked.Create('a dynamic array''s element''s');
  Fixed[1] := TTracked.Create('a static array''s element''s');
  MakeLater;
  Later();
  Text := 'text';
  Released := TTracked.Create('the program''s nil''s');
  Released := nil;
  WriteLn('the main block ends');
end.
(* Libraries: GlobalsHeld *)
(* Output:
made the unit's global
made a global's
made a record's field's
made a dynamic array's element's
made a static array's element's
made a captured variable's
the anonymous method holds it: TRUE
made the program's nil's
destroyed the program's nil's
the main block ends
destroyed a global's
destroyed a record's field's
destroyed a dynamic array's element's
destroyed a static array's element's
destroyed a captured variable's
GlobalsHeld finalized, its global held: TRUE
destroyed the unit's global
*)
