#ifndef _NC_ERRNO_H
#define _NC_ERRNO_H

/* C17 7.5, errors. The numbers are those of Windows' own C library and of POSIX. */
extern _Thread_local int __nc_errno;
#define errno __nc_errno

#define ENOENT 2
#define EIO 5
#define EBADF 9
#define ENOMEM 12
#define EACCES 13
#define EEXIST 17
#define EINVAL 22
#define EDOM 33
#define ERANGE 34
#define EILSEQ 42

#endif
