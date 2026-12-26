/* Pembungkus kecil agar kode C asli bisa dipanggil dari tes: harness apply|undo <image> <ppf> */
#include "applyppf3_linux.c"

int main(int argc, char **argv) {
    if (argc != 4) return 2;
    if (strcmp(argv[1], "undo") == 0) {
        if (OpenFiles(argv[2], argv[3])) return 1;
        int result = ApplyPPF3Patch(ppf, bin, UNDO);
        fclose(bin);
        fclose(ppf);
        return result;
    }
    return ApplyPatch(argv[2], argv[3]);
}
