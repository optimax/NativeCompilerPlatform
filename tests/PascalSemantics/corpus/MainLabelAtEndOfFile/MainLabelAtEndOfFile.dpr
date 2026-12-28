program MainLabelAtEndOfFile;

// E2074 for a label the main block jumps to but never sets, after the error at the end of the file where the main
// block's end is missing, as dcc64 37.0 reports it.
label L1;
begin
  goto L1;
