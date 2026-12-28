program WindowsHandleTypes;

{$APPTYPE CONSOLE}

{ Windows' handle and point types as Delphi's units declare them (TO-DO-PAS "Compile VCL: Delphi's Callback and Handle Types
  in the Windows Units"): DPI_AWARENESS_CONTEXT a pointer, tested with Assigned, assigned nil and compared, its constants
  passed to user32; a gesture record's POINTS System.Types' TSmallPoint, given to SmallPointToPoint and assigned one from
  PointToSmallPoint. The output is dcc64's, built with Delphi's units. }

uses
  Winapi.Windows, System.Types;

var
  Context, Other: DPI_AWARENESS_CONTEXT;
  Info: TGestureInfo;
  Notify: TGestureNotifyStruct;
  PointOf: TPoint;
  Small: TSmallPoint;
  Equal: BOOL;
begin
  Context := GetThreadDpiAwarenessContext;
  Writeln('thread ', Assigned(Context), ' ', Context <> nil);
  Other := nil;
  Writeln('nil ', Assigned(Other), ' ', Other = nil);
  Other := DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2;
  Equal := AreDpiAwarenessContextsEqual(Other, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
  Writeln('constant ', Assigned(Other), ' ', Equal, ' ', Other = DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
  Equal := AreDpiAwarenessContextsEqual(Other, DPI_AWARENESS_CONTEXT_UNAWARE);
  Writeln('unaware ', Equal, ' ', NativeInt(DPI_AWARENESS_CONTEXT_UNAWARE), ' ', NativeInt(Other));
  Writeln('size ', SizeOf(DPI_AWARENESS_CONTEXT), ' ', SizeOf(Context));
  FillChar(Info, SizeOf(Info), 0);
  Info.cbSize := SizeOf(Info);
  Info.ptsLocation.x := 120;
  Info.ptsLocation.y := -40;
  PointOf := SmallPointToPoint(Info.ptsLocation);
  Writeln('gesture ', PointOf.X, ' ', PointOf.Y, ' ', SizeOf(Info), ' ', SizeOf(Info.ptsLocation));
  Small := PointToSmallPoint(Point(-7, 300));
  Notify.ptsLocation := Small;
  Writeln('notify ', Notify.ptsLocation.x, ' ', Notify.ptsLocation.y, ' ', SizeOf(Notify));
  PointOf := SmallPointToPoint(Notify.ptsLocation);
  Writeln('back ', PointOf.X, ' ', PointOf.Y);
end.

(* Output:
thread TRUE TRUE
nil FALSE TRUE
constant TRUE TRUE TRUE
unaware FALSE -1 -4
size 8 8
gesture 120 -40 56 4
notify -7 300 24
back -7 300
*)
