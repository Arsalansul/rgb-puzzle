mergeInto(LibraryManager.library, {
    RGBPickImage__deps: ['$FS'],
    RGBPickImage: function (pathPointer, maximumBytes, callback) {
        var path = UTF8ToString(pathPointer);
        var input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/png,image/jpeg,.png,.jpg,.jpeg';
        input.style.display = 'none';
        document.body.appendChild(input);

        function complete(status) {
            input.remove();
            try {
                {{{ makeDynCall('vi', 'callback') }}}(status);
            } finally {
                if (status === 1) FS.unlink(path);
            }
        }

        input.addEventListener('cancel', function () { complete(0); }, { once: true });
        input.addEventListener('change', async function () {
            var file = input.files[0];
            if (!file) { complete(0); return; }
            if (file.size > maximumBytes) { complete(-1); return; }
            try {
                FS.writeFile(path, new Uint8Array(await file.arrayBuffer()));
            } catch (error) {
                complete(-1);
                return;
            }
            complete(1);
        }, { once: true });

        try {
            if (input.showPicker) input.showPicker();
            else input.click();
        } catch (error) {
            complete(-1);
        }
    }
});
