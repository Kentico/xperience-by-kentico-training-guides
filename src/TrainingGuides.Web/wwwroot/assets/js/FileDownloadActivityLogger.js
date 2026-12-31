window.onload = function () {
    const links = document.getElementsByTagName("a");

    for (let i = 0; i < links.length; i++) {
        if (links[i].hasAttribute("download")) {
            links[i].addEventListener("click", handleClick);
        }
    }
}

function handleClick() {
    const fileName = this.getAttribute("alt");

    kxt('customactivity', {
        type: 'filedownload',
        value: window.location.pathname,
        title: fileName ? 'File downloaded - ' + fileName : 'File downloaded',
        onerror: t => console.log(t)
    });
}