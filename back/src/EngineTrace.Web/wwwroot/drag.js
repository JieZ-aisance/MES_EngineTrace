// 拖拽辅助：Firefox 要求 dragstart 时必须 setData，否则拖不起来；Blazor 的 @ondragstart 设不了 dataTransfer，所以在这里补上
// 只处理带 data-drag-row 的元素（工艺路线页的工序行）
document.addEventListener('dragstart', e => {
    if (e.target instanceof Element && e.target.closest('[data-drag-row]')) {
        e.dataTransfer.effectAllowed = 'move';
        e.dataTransfer.setData('text/plain', '');
    }
});
