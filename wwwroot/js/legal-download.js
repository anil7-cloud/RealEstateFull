window.estarelqDownloadContract = async function (fileName, stream) {
    const buffer = await stream.arrayBuffer();

    const blob = new Blob([buffer], {
        type: "application/pdf"
    });

    const url = URL.createObjectURL(blob);

    try {
        const link = document.createElement("a");
        link.href = url;
        link.download = fileName;

        document.body.appendChild(link);
        link.click();
        link.remove();
    } finally {
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
