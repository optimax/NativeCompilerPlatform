unit BoundCallbacks;
{ The unit ExternalCallbacks.dpr uses: msvcrt's qsort declared in its interface with a parameter of a procedural type and
  bound to its library in its implementation (TO-DO-PAS "Native Pascal: Routines of a Unit's Interface Bound to a Library in
  Its Implementation"), which a call gives a routine's code. Not written as a .nlib, whose clients would not know that the
  routine is external (the command line's check of --emit-nlib). }

interface

type
  TCompare = function(A, B: PInteger): Integer; cdecl;

procedure qsort(Base: Pointer; Count, Width: NativeUInt; Compare: TCompare); cdecl;

implementation

const
  msvcrt = 'msvcrt.dll';

procedure qsort; external msvcrt;

end.
