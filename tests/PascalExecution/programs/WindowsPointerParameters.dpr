program WindowsPointerParameters;

{$APPTYPE CONSOLE}

{ Windows routines' parameters that Delphi's units declare as pointers where the metadata's arrays would be untyped const
  parameters (TO-DO-PAS "Compile VCL: Winapi's Untyped Const Parameters Where the VCL Gives Pointers"): GradientFill
  given its vertices' and its rectangle's addresses, drawing on a memory DC's bitmap of 32 bits a pixel, and
  SetGestureConfig given a configuration's address for a window of the program's. The output is dcc64's, built with
  Delphi's units. }

uses
  Winapi.Windows;

var
  DC: HDC;
  Bitmap, Old: HBITMAP;
  Vertexes: array[0..1] of TTriVertex;
  GradientRect: TGradientRect;
  Window: HWND;
  Configs: array[0..0] of TGestureConfig;
begin
  DC := CreateCompatibleDC(0);
  Bitmap := CreateBitmap(4, 1, 1, 32, nil);
  Old := SelectObject(DC, Bitmap);
  Vertexes[0].x := 0;
  Vertexes[0].y := 0;
  Vertexes[0].Red := $FF00;
  Vertexes[0].Green := 0;
  Vertexes[0].Blue := 0;
  Vertexes[0].Alpha := 0;
  Vertexes[1].x := 4;
  Vertexes[1].y := 1;
  Vertexes[1].Red := 0;
  Vertexes[1].Green := 0;
  Vertexes[1].Blue := $FF00;
  Vertexes[1].Alpha := 0;
  GradientRect.UpperLeft := 0;
  GradientRect.LowerRight := 1;
  Writeln('gradient ', GradientFill(DC, @Vertexes[0], 2, @GradientRect, 1, GRADIENT_FILL_RECT_H));
  Writeln('left ', GetPixel(DC, 0, 0), ' right ', GetPixel(DC, 3, 0));
  SelectObject(DC, Old);
  DeleteObject(Bitmap);
  DeleteDC(DC);
  Window := CreateWindowEx(0, 'STATIC', 'gestures', WS_POPUP, 0, 0, 10, 10, 0, 0, HInstance, nil);
  Configs[0].dwID := GID_PAN;
  Configs[0].dwWant := GC_PAN;
  Configs[0].dwBlock := 0;
  Writeln('gesture ', SetGestureConfig(Window, 0, 1, @Configs[0], SizeOf(TGestureConfig)));
  Writeln('window ', DestroyWindow(Window));
end.

(* Output:
gradient TRUE
left 255 right 12517439
gesture TRUE
window TRUE
*)
